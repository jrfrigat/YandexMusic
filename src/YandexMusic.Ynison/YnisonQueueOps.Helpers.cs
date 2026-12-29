using YandexMusic.Exceptions;

namespace YandexMusic.Ynison;

/// <summary>Private helpers of <see cref="YnisonQueueOps"/>.</summary>
internal static partial class YnisonQueueOps
{
    private static Queue Clear(Queue queue)
    {
        var empty = queue with
        {
            Type = QueueType.Empty,
            Items = [],
            CurrentIndex = -1,
            LiveIndex = -1,
            Shuffle = null,
        };

        return queue.Wave is { Recommended.Count: > 0 } ? TakeRecommendation(empty) : empty;
    }

    private static int FindSurvivor(Queue queue, HashSet<int> removed)
    {
        var order = GetPlayOrder(queue);
        var position = 0;
        for (var i = 0; i < order.Count; i++)
        {
            if (order[i] == queue.CurrentIndex)
            {
                position = i;
                break;
            }
        }

        for (var i = position; i < order.Count; i++)
        {
            if (!removed.Contains(order[i]))
            {
                return order[i];
            }
        }

        for (var i = position - 1; i >= 0; i--)
        {
            if (!removed.Contains(order[i]))
            {
                return order[i];
            }
        }

        throw new YandexMusicYnisonQueueBoundaryException("No item survives the removal.");
    }

    private static List<int>? InsertIntoOrder(Queue queue, int index, int count, Func<int, int> shift)
    {
        if (queue.Shuffle is null)
        {
            return null;
        }

        var order = queue.Shuffle.Select(shift).ToList();
        var isNext = queue.CurrentItem is not null && index == queue.CurrentIndex + 1;
        var position = isNext ? order.IndexOf(shift(queue.CurrentIndex)) + 1 : order.Count;
        for (var i = 0; i < count; i++)
        {
            order.Insert(position + i, index + i);
        }

        return order;
    }

    private static List<int>? MapOrder(Queue queue, Func<int, int> map)
        => queue.Shuffle?.Select(map).ToList();

    private static List<int>? MapNullableOrder(Queue queue, Func<int, int?> map)
    {
        if (queue.Shuffle is null)
        {
            return null;
        }

        var order = new List<int>(queue.Shuffle.Count);
        foreach (var index in queue.Shuffle)
        {
            if (map(index) is { } mapped)
            {
                order.Add(mapped);
            }
        }

        return order;
    }

    private static HashSet<string> GetUpcomingIds(Queue queue)
    {
        var order = GetPlayOrder(queue);
        var start = 0;
        if (queue.CurrentItem is not null)
        {
            for (var i = 0; i < order.Count; i++)
            {
                if (order[i] == queue.CurrentIndex)
                {
                    start = i;
                    break;
                }
            }
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = start; i < order.Count; i++)
        {
            ids.Add(queue.Items[order[i]].Id);
        }

        return ids;
    }
}
