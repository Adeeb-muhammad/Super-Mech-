#nullable enable
using System;
using System.Collections.Generic;

/// <summary>
/// Turns a saved slot-to-part-id map into the parts the workshop can actually equip.
///
/// This mapping used to live inside the Godot screen, where a save that pointed at a part the
/// catalogue no longer has was dropped without a word: the screen then reported a clean load
/// while showing a different build than the one that was saved. Kept pure, like the codec, so
/// the mapping and the warnings it produces can be unit-tested without the engine.
/// </summary>
public static class WorkshopLoadoutResolver
{
    /// <summary>The parts that could be equipped, and one line per saved entry that was dropped.</summary>
    public sealed class Result
    {
        public Dictionary<MechPartSlot, WorkshopPartDefinition> Parts { get; } = new();
        public List<string> Rejected { get; } = new();

        public bool HasRejections => Rejected.Count > 0;
    }

    public static Result Resolve(
        IReadOnlyDictionary<string, string>? equippedPartIds,
        Func<string, WorkshopPartDefinition?>? findById)
    {
        var result = new Result();

        if (equippedPartIds == null || findById == null)
            return result;

        foreach (KeyValuePair<string, string> entry in equippedPartIds)
        {
            if (!Enum.TryParse(entry.Key, ignoreCase: true, out MechPartSlot slot) ||
                !Enum.IsDefined(typeof(MechPartSlot), slot))
            {
                result.Rejected.Add($"'{entry.Key}' is not a workshop slot.");
                continue;
            }

            string partId = entry.Value?.Trim() ?? "";
            if (partId.Length == 0)
            {
                result.Rejected.Add($"{slot}: the saved part id is empty.");
                continue;
            }

            WorkshopPartDefinition? part = findById(partId);
            if (part == null)
            {
                result.Rejected.Add($"{slot}: '{partId}' is not in the catalogue.");
                continue;
            }

            if (!part.HasValidData())
            {
                result.Rejected.Add($"{slot}: '{partId}' has invalid part data.");
                continue;
            }

            if (part.Slot != slot)
            {
                result.Rejected.Add($"{slot}: '{partId}' is a {part.Slot} part.");
                continue;
            }

            result.Parts[slot] = part;
        }

        return result;
    }
}
