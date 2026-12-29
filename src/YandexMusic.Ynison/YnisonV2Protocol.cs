namespace YandexMusic.Ynison;

/// <summary>Describes the device a v2 connect command announces.</summary>
/// <param name="Id">The device identifier.</param>
/// <param name="Title">The device title.</param>
/// <param name="Type">The device type.</param>
/// <param name="AppName">The application name.</param>
/// <param name="AppVersion">The application version.</param>
/// <param name="CanBePlayer">Whether the device can play sound.</param>
/// <param name="CanBeRemoteController">Whether the device can control others.</param>
/// <param name="CanBeVolumeControlled">Whether its volume can be changed remotely.</param>
/// <param name="Volume">The volume in [0.0; 1.0].</param>
/// <param name="ConnectionType">How the device joins the session.</param>
/// <param name="IsActive">Whether the device claims the active role.</param>
internal sealed record V2ConnectDevice(
    string Id,
    string Title,
    DeviceType Type,
    string AppName,
    string AppVersion,
    bool CanBePlayer,
    bool CanBeRemoteController,
    bool CanBeVolumeControlled,
    double Volume,
    ConnectionType ConnectionType,
    bool IsActive);

/// <summary>Shared protocol v2 message construction and decoding helpers.</summary>
internal static class YnisonV2Protocol
{
    public const string ServicePath = "ynison_state.v2.YnisonStateService/PutYnisonState";
    private const string TargetApiVersion = "0.0.1";

    private static readonly string[] DeviceTypeNames =
    [
        "UNSPECIFIED",
        "WEB",
        "ANDROID",
        "IOS",
        "SMART_SPEAKER",
        "WEB_TV",
        "ANDROID_TV",
        "APPLE_TV",
        "ANDROID_WEAR",
        "WEB_DESKTOP",
    ];

    public static bool IsValidSpeed(double speed) => double.IsFinite(speed) && speed > 0;

    public static string NewRevision() => Guid.NewGuid().ToString();

    public static V2PutYnisonStateRequest CreateRequest(V2PutYnisonStateRequest request)
        => request with
        {
            Rid = Guid.NewGuid().ToString(),
            ActivityInterceptionType = "DO_NOT_INTERCEPT_BY_DEFAULT",
            TargetApiVersion = new V2ApiVersion { Version = TargetApiVersion },
        };

    public static V2PutYnisonStateRequest EncodeConnect(
        V2ConnectDevice device,
        PlaybackState? state,
        long actionMs)
    {
        if (state is null)
        {
            var version = new StateVersion(NewRevision(), device.Id, actionMs);
            state = new PlaybackState
            {
                Status = new PlaybackStatus { Version = version },
            };
        }

        state = state with { Status = LimitStatus(state) };
        state = RewindToAction(state, ref actionMs);
        var snapshot = new V2DeviceSnapshot
        {
            Info = new V2DeviceInfo
            {
                DeviceId = device.Id,
                Title = device.Title,
                Type = DeviceTypeName(device.Type),
                AppName = device.AppName,
                AppVersion = device.AppVersion,
            },
            Capabilities = new V2DeviceCapabilities
            {
                CanBePlayer = device.CanBePlayer,
                CanBeRemoteController = device.CanBeRemoteController,
                CanBeVolumeControlled = device.CanBeVolumeControlled,
            },
            VolumeInfo = new V2DeviceVolume { Volume = device.Volume },
            ConnectionType = ConnectionTypeName(device.ConnectionType),
            IsCurrentlyActive = device.IsActive || device.ConnectionType == ConnectionType.PrivateGroup,
        };
        var command = new V2ConnectCommand
        {
            PlayerStateSnapshot = new V2PlayerStateSnapshot
            {
                State = EncodePlayerState(state),
                Version = EncodeVersion(state.Status.Version.Id, actionMs),
            },
            DeviceSnapshot = snapshot,
        };
        return CreateRequest(new V2PutYnisonStateRequest { ConnectCommand = command });
    }

    public static V2PutYnisonStateRequest EncodeStatus(PlaybackState state, string revision, long actionMs)
        => CreateRequest(new V2PutYnisonStateRequest
        {
            PlayerStateCommand = new V2PlayerStateCommand
            {
                UpdatePlayingStatus = EncodePlayingStatus(state),
                Version = EncodeVersion(revision, actionMs),
            },
        });

    public static V2PutYnisonStateRequest EncodeOptions(PlaybackState state, string revision, long actionMs)
        => CreateRequest(new V2PutYnisonStateRequest
        {
            PlayerStateCommand = new V2PlayerStateCommand
            {
                UpdateOptions = YnisonV2QueueCodec.EncodeOptions(state),
                Version = EncodeVersion(revision, actionMs),
            },
        });

    public static V2PutYnisonStateRequest EncodeState(PlaybackState state, string revision, long actionMs)
        => CreateRequest(new V2PutYnisonStateRequest
        {
            PlayerStateCommand = new V2PlayerStateCommand
            {
                UpdateState = EncodePlayerState(state),
                Version = EncodeVersion(revision, actionMs),
            },
        });

    public static V2PlayerState EncodePlayerState(PlaybackState state)
    {
        var baseState = state.RawV2State ?? new V2PlayerState();
        return baseState with
        {
            PlayingStatus = EncodePlayingStatus(state),
            Queue = YnisonV2QueueCodec.EncodeQueue(state.Queue),
            Options = YnisonV2QueueCodec.EncodeOptions(state),
            FallbackMeta = YnisonV2QueueCodec.EncodeFallbackMeta(state),
        };
    }

    public static V2PlayingStatus EncodePlayingStatus(PlaybackState state)
    {
        var limited = LimitStatus(state);
        var baseStatus = limited.RawV2Status ?? new V2PlayingStatus();
        return baseStatus with
        {
            ProgressMs = limited.PositionMs,
            DurationMs = limited.DurationMs,
            Paused = limited.Paused,
            PlaybackSpeed = limited.Speed,
        };
    }

    public static PlaybackStatus LimitStatus(PlaybackState state)
    {
        var status = state.Status;
        var item = state.CurrentItem;
        var isUnknownQueue = state.Queue.Type == QueueType.Unknown;
        var isSent = item is not null && state.Queue.Type != QueueType.LocalTracks;
        var isMeasured = isUnknownQueue || (isSent && item!.Type != ItemType.Infinite);
        var duration = isMeasured ? Math.Max(0, status.DurationMs) : 0;
        var position = Math.Min(Math.Max(0, status.PositionMs), duration);
        var speed = IsValidSpeed(status.Speed) ? status.Speed : 1.0;
        return status with
        {
            PositionMs = position,
            DurationMs = duration,
            Speed = speed,
        };
    }

    public static StateVersion DecodeVersion(V2PlayerStateVersion? version)
        => version is null
            ? new StateVersion()
            : new StateVersion(version.Revision ?? string.Empty, string.Empty, version.ActionTimestampMs);

    public static PlaybackStatus DecodeStatus(V2PlayingStatus message, StateVersion version, long sentMs, long nowMs)
    {
        var speed = IsValidSpeed(message.PlaybackSpeed) ? message.PlaybackSpeed : 1.0;
        var sent = new PlaybackStatus
        {
            PositionMs = message.ProgressMs,
            DurationMs = message.DurationMs,
            Paused = message.Paused,
            Speed = speed,
            TimestampMs = sentMs,
            Version = version,
            RawV2Status = message,
        };
        return new PlaybackStatus
        {
            PositionMs = sent.GetPositionMs(nowMs),
            DurationMs = message.DurationMs,
            Paused = message.Paused,
            Speed = speed,
            TimestampMs = nowMs,
            Version = version,
            RawV2Status = message,
        };
    }

    public static List<PlaybackDevice> DecodeDevices(IReadOnlyList<V2Device>? devices)
    {
        var result = new List<PlaybackDevice>();
        if (devices is null)
        {
            return result;
        }

        foreach (var device in devices)
        {
            var info = device.Info ?? new V2DeviceInfo();
            var capabilities = device.Capabilities ?? new V2DeviceCapabilities();
            result.Add(new PlaybackDevice
            {
                Id = info.DeviceId ?? string.Empty,
                Title = info.Title ?? string.Empty,
                Type = DecodeDeviceType(info.Type),
                AppName = info.AppName ?? string.Empty,
                AppVersion = info.AppVersion ?? string.Empty,
                CanBePlayer = capabilities.CanBePlayer,
                CanBeRemoteController = capabilities.CanBeRemoteController,
                CanBeVolumeControlled = capabilities.CanBeVolumeControlled,
                Volume = device.VolumeInfo?.Volume ?? 0.0,
                IsOffline = device.IsOffline,
            });
        }

        return result;
    }

    public static string DeviceTypeName(DeviceType type)
    {
        var index = (int)type;
        return index >= 0 && index < DeviceTypeNames.Length ? DeviceTypeNames[index] : "UNSPECIFIED";
    }

    public static DeviceType DecodeDeviceType(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return DeviceType.Unspecified;
        }

        for (var i = 0; i < DeviceTypeNames.Length; i++)
        {
            if (string.Equals(DeviceTypeNames[i], value, StringComparison.Ordinal))
            {
                return (DeviceType)i;
            }
        }

        if (YnisonV2Wire.TryEnumNumber(value, out var number) && number >= 0 && number < DeviceTypeNames.Length)
        {
            return (DeviceType)number;
        }

        return DeviceType.Unspecified;
    }

    public static string ConnectionTypeName(ConnectionType type) => type switch
    {
        ConnectionType.PrivateGroup => "PRIVATE_GROUP",
        ConnectionType.Spectator => "SPECTATOR",
        _ => "STANDARD",
    };

    private static V2PlayerStateVersion EncodeVersion(string revision, long actionMs)
        => new() { Revision = revision, ActionTimestampMs = actionMs };

    private static PlaybackState RewindToAction(PlaybackState state, ref long actionMs)
    {
        var status = state.Status;
        if (status.Paused || status.Speed <= 0 || status.TimestampMs <= actionMs)
        {
            return state;
        }

        var startedMs = status.TimestampMs - (long)(status.PositionMs / status.Speed);
        actionMs = Math.Max(actionMs, startedMs);
        var positionMs = Math.Max(0, status.PositionMs - (long)((status.TimestampMs - actionMs) * status.Speed));
        return state with
        {
            Status = status with { PositionMs = positionMs, TimestampMs = actionMs },
        };
    }
}
