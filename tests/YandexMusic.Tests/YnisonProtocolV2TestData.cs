namespace YandexMusic.Tests;

/// <summary>Protocol v2 frames shared by the Ynison v2 tests.</summary>
internal static class YnisonProtocolV2TestData
{
    internal const string Redirect =
        """{"host":"ynison-fallback.music.yandex.ru","redirect_ticket":"ticket-1","session_id":"42"}""";

    internal const string UnsupportedProtocolFrame =
        """
        {"error":{"details":{"ynison-error-code":"400090005","ynison-backoff-millis":"0:1000:5000:30000"},
        "grpc_code":9,"http_code":400,"http_status":"Bad Request","message":"fake: protocol is not supported"}}
        """;

    internal const string FallbackFrame =
        """
        {"error":{"details":{"ynison-error-code":"400090004","contract_code":"CONTRACT_V1_FALLBACK_REQUIRED",
        "reason":"ACTIVE_DEVICE_USES_V1","command_applied":"false","rid":"rid-1"},
        "grpc_code":9,"http_code":400,"message":"fake: active device uses v1"}}
        """;

    internal const string FullStateFrame =
        """
        {
          "full_state": {
            "player_state": {
              "state": {
                "playing_status": {"progress_ms":"1000","duration_ms":"200000","paused":true,"playback_speed":1.0},
                "queue": {
                  "wave_queue": {
                    "current_playable_index": 1,
                    "live_playable_index": 3,
                    "playable_list": [
                      {"track":{"id":"1000","album_id":"a0"},"track_source_key":1},
                      {"track":{"id":"1001","album_id":"a1"},"batch_id":"b1","track_source_key":1},
                      {"track":{"id":"1002"},"track_source_key":1}
                    ],
                    "track_sources": [
                      {"key":1,"track_source":{
                        "wave_source":{"source_type":"ONLINE_BY_DEFAULT","seeds":["user:onyourwave"]},
                        "analytics_context":{"from":"wave"}}}
                    ]
                  }
                },
                "options": {"repeat_mode":"REPEAT_MODE_ALL","shuffle":{"playable_indices":[1,0,2]}},
                "fallback_meta": {"title":"Second","cover_url":"cover-1"}
              },
              "version": {"revision":"rev-1","action_timestamp_ms":"0"}
            },
            "devices": [
              {"info":{"device_id":"device-a","title":"Web","type":"WEB","app_name":"web"},
               "capabilities":{"can_be_player":true,"can_be_remote_controller":true,"can_be_volume_controlled":true},
               "volume_info":{"volume":0.6}}
            ],
            "active_device_id": "device-a"
          },
          "rid": "srv-1"
        }
        """;

    internal const string V1StateFrame =
        """
        {"player_state": {
           "status": {"progress_ms": "1000", "duration_ms": "180000", "paused": true, "playback_speed": 1},
           "player_queue": {"entity_id": "e", "entity_type": "PLAYLIST", "current_playable_index": 0,
             "playable_list": [{"playable_id": "1", "playable_type": "TRACK", "from": "f", "title": "A"}]}},
         "devices": [], "active_device_id_optional": "", "timestamp_ms": "1", "rid": "r"}
        """;

    internal const string ActivePlayerStateFrame =
        """
        {
          "full_state": {
            "player_state": {
              "state": {
                "playing_status": {"progress_ms":"1000","duration_ms":"10000","paused":false,"playback_speed":1.0},
                "queue": {
                  "wave_queue": {
                    "current_playable_index": 0,
                    "live_playable_index": 2,
                    "playable_list": [
                      {"track":{"id":"101","album_id":"a1"},"track_source_key":1},
                      {"track":{"id":"102","album_id":"a2"},"track_source_key":1}
                    ],
                    "track_sources": [
                      {"key":1,"track_source":{
                        "wave_source":{"source_type":"ONLINE_BY_DEFAULT","seeds":["user:onyourwave"]},
                        "analytics_context":{"from":"wave"}}}
                    ]
                  }
                },
                "options": {"repeat_mode":"REPEAT_MODE_NONE_BY_DEFAULT"},
                "fallback_meta": {"title":"First"}
              },
              "version": {"revision":"rev-1","action_timestamp_ms":"0"}
            },
            "devices": [
              {"info":{"device_id":"me","title":"Kitchen","type":"WEB","app_name":"test-app"},
               "capabilities":{"can_be_player":true,"can_be_remote_controller":true,"can_be_volume_controlled":true},
               "volume_info":{"volume":0.5}}
            ],
            "active_device_id": "me"
          },
          "rid": "srv-me"
        }
        """;

    private const string FallbackTemplate =
        """
        {"error":{"details":{"ynison-error-code":"400090004","contract_code":"CONTRACT_V1_FALLBACK_REQUIRED",
        "reason":"__REASON__","command_applied":"__APPLIED__","rid":"__RID__"},
        "grpc_code":9,"http_code":400,"message":"fake: active device uses v1"}}
        """;

    private const string UpdateStatusTemplate =
        """
        {"forwarded_player_state_command":{
          "update_playing_status":{"progress_ms":"5000","duration_ms":"200000","paused":__PAUSED__,"playback_speed":1.0},
          "version":{"revision":"__REVISION__","action_timestamp_ms":"0"}},
         "rid":"srv-2"}
        """;

    private const string UpdateOptionsTemplate =
        """
        {"forwarded_player_state_command":{
          "update_options":{"repeat_mode":"__REPEAT__","shuffle":{"playable_indices":[2,1,0]}},
          "version":{"revision":"__REVISION__","action_timestamp_ms":"0"}},
         "rid":"srv-3"}
        """;

    private const string DeviceStatesUpdateTemplate =
        """
        {"device_states_update":{"devices":[
          {"info":{"device_id":"__DEVICE__","title":"Phone","type":"ANDROID","app_name":"mobile"},
           "capabilities":{"can_be_player":true,"can_be_remote_controller":true,"can_be_volume_controlled":false},
           "volume_info":{"volume":0.25},"is_offline":true}
        ]},"rid":"srv-4"}
        """;

    internal static string FallbackFrameWith(string rid, string reason = "ACTIVE_DEVICE_USES_V1", string applied = "false")
        => FallbackTemplate.Replace("__REASON__", reason).Replace("__APPLIED__", applied).Replace("__RID__", rid);

    internal static string UpdateStatusFrame(bool paused, string revision = "rev-2")
        => UpdateStatusTemplate
            .Replace("__PAUSED__", paused ? "true" : "false")
            .Replace("__REVISION__", revision);

    internal static string UpdateOptionsFrame(string repeatMode, string revision = "rev-3")
        => UpdateOptionsTemplate
            .Replace("__REPEAT__", repeatMode)
            .Replace("__REVISION__", revision);

    internal static string DeviceStatesUpdateFrame(string deviceId = "device-b")
        => DeviceStatesUpdateTemplate.Replace("__DEVICE__", deviceId);
}
