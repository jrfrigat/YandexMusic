using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>Navigation and edit operations over the immutable public <see cref="Queue"/> model.</summary>
internal static partial class YnisonQueueOps
{
    /// <summary>Whether <paramref name="order"/> is a permutation of all indices of a queue of <paramref name="size"/> items.</summary>
    /// <param name="order">The playback order.</param>
    /// <param name="size">The number of items in the queue.</param>
    /// <returns><see langword="true"/> when the order is valid.</returns>
    internal static bool IsValidOrder(IReadOnlyList<int>? order, int size)
    {
        if (order is null || order.Count != size)
        {
            return false;
        }

        var seen = new bool[size];
        foreach (var index in order)
        {
            if (index < 0 || index >= size || seen[index])
            {
                return false;
            }

            seen[index] = true;
        }

        return true;
    }

    /// <summary>Restores the protocol invariants of a queue: invalid shuffle is dropped and indices are clamped.</summary>
    /// <param name="queue">The queue to normalize.</param>
    /// <returns>The normalized queue.</returns>
    internal static Queue Normalize(Queue queue)
    {
        var size = queue.Items.Count;
        var shuffle = IsValidOrder(queue.Shuffle, size) ? queue.Shuffle : null;
        if (size == 0)
        {
            return queue with { CurrentIndex = -1, LiveIndex = -1, Shuffle = null };
        }

        var current = Math.Min(Math.Max(queue.CurrentIndex, -1), size - 1);
        var live = queue.Wave is not null
            ? Math.Min(Math.Max(queue.LiveIndex, current), size - 1)
            : size;
        var type = queue.Type == QueueType.Empty ? QueueType.Tracks : queue.Type;
        return queue with { Type = type, CurrentIndex = current, LiveIndex = live, Shuffle = shuffle };
    }

    /// <summary>Gets the item indices in playback order (shuffle order when enabled).</summary>
    /// <param name="queue">The queue.</param>
    /// <returns>The playback order.</returns>
    internal static IReadOnlyList<int> GetPlayOrder(Queue queue)
    {
        if (IsValidOrder(queue.Shuffle, queue.Items.Count))
        {
            return queue.Shuffle!;
        }

        var order = new int[queue.Items.Count];
        for (var i = 0; i < order.Length; i++)
        {
            order[i] = i;
        }

        return order;
    }

    /// <summary>Finds the item next to the current one in playback order.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="delta">The shift: 1 for next, -1 for previous.</param>
    /// <param name="wrap">Whether to wrap around the end of the playback order.</param>
    /// <returns>The item index, or <see langword="null"/> when the shift leaves the queue.</returns>
    internal static int? FindNeighbour(Queue queue, int delta, bool wrap = false)
    {
        if (queue.CurrentItem is null)
        {
            return null;
        }

        var order = GetPlayOrder(queue);
        var position = -1;
        for (var i = 0; i < order.Count; i++)
        {
            if (order[i] == queue.CurrentIndex)
            {
                position = i;
                break;
            }
        }

        if (position < 0)
        {
            return null;
        }

        var target = position + delta;
        if (wrap)
        {
            target = ((target % order.Count) + order.Count) % order.Count;
        }

        return target >= 0 && target < order.Count ? order[target] : null;
    }

    /// <summary>Makes an item current, extending the reached index for wave queues.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="index">The item index.</param>
    /// <returns>The queue with the selected item.</returns>
    /// <exception cref="YandexMusicYnisonQueueBoundaryException">The index is outside the queue.</exception>
    internal static Queue Select(Queue queue, int index)
    {
        RequireIndex(queue, index);
        var live = queue.Wave is not null ? Math.Max(queue.LiveIndex, index) : queue.Items.Count;
        return queue with { CurrentIndex = index, LiveIndex = live };
    }

    /// <summary>Turns shuffle on or off; the playback order starts with the current item.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="enabled">Whether to enable shuffle.</param>
    /// <param name="random">The random source.</param>
    /// <returns>The queue with the new playback order.</returns>
    internal static Queue SetShuffle(Queue queue, bool enabled, Random? random = null)
    {
        if (!enabled || queue.Items.Count == 0)
        {
            return queue with { Shuffle = null };
        }

        var others = new List<int>(queue.Items.Count);
        for (var i = 0; i < queue.Items.Count; i++)
        {
            if (i != queue.CurrentIndex)
            {
                others.Add(i);
            }
        }

        var rng = random ?? Random.Shared;
        for (var i = others.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (others[i], others[j]) = (others[j], others[i]);
        }

        var order = new List<int>(queue.Items.Count);
        if (queue.CurrentItem is not null)
        {
            order.Add(queue.CurrentIndex);
        }

        order.AddRange(others);
        return queue with { Shuffle = order };
    }

    /// <summary>Inserts items into an editable tracks queue at the given original-order index.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="items">The items to insert.</param>
    /// <param name="at">The index before which to insert; the end when <see langword="null"/>.</param>
    /// <returns>The queue with the inserted items.</returns>
    internal static Queue Insert(Queue queue, IReadOnlyList<QueueItem> items, int? at = null)
    {
        RequireEditable(queue);
        var size = queue.Items.Count;
        var count = items.Count;
        var index = at ?? size;
        if (index < 0 || index > size)
        {
            throw new YandexMusicYnisonQueueBoundaryException(
                $"Cannot insert at {index} into a queue of {size} items.");
        }

        if (count == 0)
        {
            return queue;
        }

        int Shift(int oldIndex) => oldIndex >= index ? oldIndex + count : oldIndex;

        var current = size > 0 ? Shift(queue.CurrentIndex) : 0;
        var live = queue.Wave is not null
            ? Math.Max(Shift(queue.LiveIndex), current)
            : size + count;
        var list = new List<QueueItem>(size + count);
        list.AddRange(queue.Items.Take(index));
        list.AddRange(items);
        list.AddRange(queue.Items.Skip(index));

        var extended = queue with
        {
            Type = QueueType.Tracks,
            Items = list,
            CurrentIndex = current,
            LiveIndex = live,
            Shuffle = InsertIntoOrder(queue, index, count, Shift),
        };

        return DropQueuedRecommendations(extended);
    }

    /// <summary>Removes items from an editable tracks queue by their original-order indices.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="indices">The indices to remove.</param>
    /// <returns>The queue without the removed items.</returns>
    internal static Queue Remove(Queue queue, IReadOnlyList<int> indices)
    {
        RequireEditable(queue);
        var removed = new HashSet<int>();
        foreach (var index in indices)
        {
            if (!removed.Add(index))
            {
                throw new YandexMusicYnisonQueueBoundaryException("Removed indices must not repeat.");
            }

            RequireIndex(queue, index);
        }

        if (removed.Count == 0)
        {
            return queue;
        }

        if (removed.Count == queue.Items.Count)
        {
            return Clear(queue);
        }

        var survivors = new List<int>(queue.Items.Count - removed.Count);
        for (var i = 0; i < queue.Items.Count; i++)
        {
            if (!removed.Contains(i))
            {
                survivors.Add(i);
            }
        }

        var newIndices = new Dictionary<int, int>(survivors.Count);
        for (var newIndex = 0; newIndex < survivors.Count; newIndex++)
        {
            newIndices[survivors[newIndex]] = newIndex;
        }

        var current = queue.CurrentItem is not null ? newIndices[FindSurvivor(queue, removed)] : -1;
        var live = survivors.Count;
        if (queue.Wave is not null)
        {
            var reached = survivors.Count(index => index <= queue.LiveIndex);
            live = Math.Max(reached - 1, current);
        }

        var mappedShuffle = MapNullableOrder(queue, old => newIndices.TryGetValue(old, out var mapped) ? mapped : null);
        return queue with
        {
            Items = [.. survivors.Select(index => queue.Items[index])],
            CurrentIndex = current,
            LiveIndex = live,
            Shuffle = mappedShuffle,
        };
    }

    /// <summary>Moves an item inside an editable tracks queue.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="fromIndex">The original index before the move.</param>
    /// <param name="toIndex">The index of the same item after the move.</param>
    /// <returns>The queue with the moved item.</returns>
    internal static Queue Move(Queue queue, int fromIndex, int toIndex)
    {
        RequireEditable(queue);
        RequireIndex(queue, fromIndex);
        RequireIndex(queue, toIndex);

        var items = queue.Items.ToList();
        var item = items[fromIndex];
        items.RemoveAt(fromIndex);
        items.Insert(toIndex, item);

        int Shift(int oldIndex)
        {
            if (oldIndex == fromIndex)
            {
                return toIndex;
            }

            if (fromIndex < oldIndex && oldIndex <= toIndex)
            {
                return oldIndex - 1;
            }

            if (toIndex <= oldIndex && oldIndex < fromIndex)
            {
                return oldIndex + 1;
            }

            return oldIndex;
        }

        var current = Shift(queue.CurrentIndex);
        var live = queue.Wave is not null ? Math.Max(Shift(queue.LiveIndex), current) : items.Count;
        return queue with
        {
            Items = items,
            CurrentIndex = current,
            LiveIndex = live,
            Shuffle = MapOrder(queue, Shift),
        };
    }

    /// <summary>Turns the first wave recommendation into the current item when the queue has none next.</summary>
    /// <param name="queue">The queue.</param>
    /// <returns>The extended queue.</returns>
    internal static Queue TakeRecommendation(Queue queue)
    {
        if (queue.Wave is null || queue.Wave.Recommended.Count == 0)
        {
            throw new YandexMusicYnisonQueueBoundaryException("There is no next item in the queue.");
        }

        var item = queue.Wave.Recommended[0];
        var remaining = queue.Wave.Recommended.Skip(1).ToList();
        var size = queue.Items.Count;
        var items = queue.Items.Append(item).ToList();
        var shuffle = queue.Shuffle is not null ? queue.Shuffle.Append(size).ToList() : null;
        var wave = queue.Wave with { Recommended = remaining };
        return queue with
        {
            Type = QueueType.Tracks,
            Items = items,
            CurrentIndex = size,
            LiveIndex = size,
            Shuffle = shuffle,
            Wave = wave,
        };
    }

    /// <summary>Chooses recommendations that may extend a wave queue without repeating upcoming items.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="items">The received recommendations.</param>
    /// <param name="isFinished">Whether the queue has finished playing.</param>
    /// <returns>The suitable recommendations.</returns>
    internal static IReadOnlyList<QueueItem> ChooseRecommendations(Queue queue, IReadOnlyList<QueueItem> items, bool isFinished)
    {
        var upcoming = GetUpcomingIds(queue);
        if (queue.Wave is not null)
        {
            foreach (var item in queue.Wave.Recommended)
            {
                upcoming.Add(item.Id);
            }
        }

        var queued = new HashSet<string>(queue.Items.Select(item => item.Id), StringComparer.Ordinal);
        var suitable = items.Where(item => !upcoming.Contains(item.Id)).ToList();
        var fresh = suitable.Where(item => !queued.Contains(item.Id)).ToList();
        if (fresh.Count > 0)
        {
            return fresh;
        }

        if (suitable.Count > 0 || !isFinished || queue.CurrentItem is null)
        {
            return suitable;
        }

        return items.Where(item => queue.CurrentItem.SameItem(item)).ToList();
    }

    /// <summary>Removes wave recommendations that are already queued ahead.</summary>
    /// <param name="queue">The queue.</param>
    /// <returns>The queue without duplicate recommendations.</returns>
    internal static Queue DropQueuedRecommendations(Queue queue)
    {
        if (queue.Wave is null || queue.Wave.Recommended.Count == 0)
        {
            return queue;
        }

        var upcoming = GetUpcomingIds(queue);
        var filtered = queue.Wave.Recommended.Where(item => !upcoming.Contains(item.Id)).ToList();
        return filtered.Count == queue.Wave.Recommended.Count
            ? queue
            : queue with { Wave = queue.Wave with { Recommended = filtered } };
    }

    /// <summary>Checks that a queue is of an editable kind (<see cref="QueueType.Empty"/> or <see cref="QueueType.Tracks"/>).</summary>
    /// <param name="queue">The queue.</param>
    /// <exception cref="YandexMusicYnisonUnsupportedException">The queue kind cannot be edited.</exception>
    internal static void RequireEditable(Queue queue)
    {
        if (queue.Type is not (QueueType.Empty or QueueType.Tracks))
        {
            throw new YandexMusicYnisonUnsupportedException($"A queue of type {queue.Type} cannot be edited.");
        }
    }

    /// <summary>Checks that an index points to an item of the queue.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="index">The index to check.</param>
    /// <exception cref="YandexMusicYnisonQueueBoundaryException">The index is outside the queue.</exception>
    internal static void RequireIndex(Queue queue, int index)
    {
        if (index < 0 || index >= queue.Items.Count)
        {
            throw new YandexMusicYnisonQueueBoundaryException(
                $"Index {index} is outside a queue of {queue.Items.Count} items.");
        }
    }
}
