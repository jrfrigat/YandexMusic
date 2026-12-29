namespace YandexMusic.Ynison;

/// <summary>Recommendation and description helpers over the public queue model.</summary>
internal static partial class YnisonQueueOps
{
    /// <summary>Whether a wave recommendation is already known for the queue.</summary>
    /// <param name="queue">The queue.</param>
    /// <returns><see langword="true"/> when the wave has a recommendation.</returns>
    internal static bool HasRecommendation(Queue queue)
        => queue.Wave is { Recommended.Count: > 0 };

    /// <summary>Appends suitable wave recommendations to the queue.</summary>
    /// <param name="queue">The queue with a wave session.</param>
    /// <param name="items">The received recommendations.</param>
    /// <param name="isFinished">Whether the queue has finished playing.</param>
    /// <returns>The queue with the chosen recommendations appended.</returns>
    internal static Queue AddRecommendations(Queue queue, IReadOnlyList<QueueItem> items, bool isFinished = false)
    {
        if (queue.Wave is null)
        {
            return queue;
        }

        var chosen = ChooseRecommendations(queue, items, isFinished);
        if (chosen.Count == 0)
        {
            return queue;
        }

        var recommended = new List<QueueItem>(queue.Wave.Recommended.Count + chosen.Count);
        recommended.AddRange(queue.Wave.Recommended);
        recommended.AddRange(chosen);
        return queue with { Wave = queue.Wave with { Recommended = recommended } };
    }

    /// <summary>Fills the current item's missing title and cover without changing known values.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="title">The title to fill when the item has none.</param>
    /// <param name="coverUrl">The cover URL to fill when the item has none.</param>
    /// <returns>The updated queue, or the same instance when nothing changed.</returns>
    internal static Queue DescribeCurrent(Queue queue, string title, string? coverUrl)
    {
        var current = queue.CurrentItem;
        if (current is null)
        {
            return queue;
        }

        var updated = current with
        {
            Title = current.Title.Length == 0 ? title : current.Title,
            CoverUrl = current.CoverUrl ?? coverUrl,
        };
        if (ReferenceEquals(updated, current) || updated == current)
        {
            return queue;
        }

        var items = queue.Items.ToList();
        items[queue.CurrentIndex] = updated;
        return queue with { Items = items };
    }
}
