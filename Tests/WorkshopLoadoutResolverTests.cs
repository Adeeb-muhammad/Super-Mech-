using System.Collections.Generic;
using Xunit;

/// <summary>
/// The workshop used to translate a saved slot map into equipped parts inline, dropping
/// anything it could not place without telling anyone. These tests hold the extracted
/// resolver to the behaviour that replaced it: equip what can be placed, and say what could not.
/// </summary>
public sealed class WorkshopLoadoutResolverTests
{
    private static WorkshopLoadoutResolver.Result Resolve(params (string Slot, string PartId)[] entries)
    {
        var saved = new Dictionary<string, string>();
        foreach ((string slot, string partId) in entries)
            saved[slot] = partId;

        return WorkshopLoadoutResolver.Resolve(saved, WorkshopCatalog.FindById);
    }

    [Fact]
    public void Resolve_KeepsSavedPartsThatExistInTheirSlot()
    {
        WorkshopLoadoutResolver.Result result = Resolve(
            ("Frame", "frame_bastion"),
            ("Mobility", "mobility_scout"),
            ("Core", "core_compact"));

        Assert.False(result.HasRejections);
        Assert.Equal(MechPartSlot.Frame, result.Parts[MechPartSlot.Frame].Slot);
        Assert.Equal("frame_bastion", result.Parts[MechPartSlot.Frame].Id);
        Assert.Equal("mobility_scout", result.Parts[MechPartSlot.Mobility].Id);
        Assert.Equal("core_compact", result.Parts[MechPartSlot.Core].Id);
        Assert.False(result.Parts.ContainsKey(MechPartSlot.Utility));
    }

    [Fact]
    public void Resolve_ReportsAPartTheCatalogueNoLongerHas()
    {
        WorkshopLoadoutResolver.Result result = Resolve(
            ("Frame", "frame_starter"),
            ("Utility", "utility_removed_in_a_later_build"));

        Assert.True(result.HasRejections);
        Assert.Single(result.Rejected);
        Assert.Contains("utility_removed_in_a_later_build", result.Rejected[0]);
        Assert.Contains("Utility", result.Rejected[0]);
        Assert.False(result.Parts.ContainsKey(MechPartSlot.Utility));
    }

    [Fact]
    public void Resolve_ReportsAPartSavedUnderTheWrongSlot()
    {
        WorkshopLoadoutResolver.Result result = Resolve(
            ("Frame", "frame_starter"),
            ("Core", "mobility_walker"));

        Assert.True(result.HasRejections);
        Assert.Contains("is a Mobility part", result.Rejected[0]);
        Assert.False(result.Parts.ContainsKey(MechPartSlot.Core));
    }

    [Fact]
    public void Resolve_ReportsAnUnknownSlotName()
    {
        WorkshopLoadoutResolver.Result result = Resolve(
            ("Frame", "frame_starter"),
            ("Shoulders", "frame_starter"));

        Assert.True(result.HasRejections);
        Assert.Contains("not a workshop slot", result.Rejected[0]);
        Assert.Single(result.Parts);
    }

    [Fact]
    public void Resolve_ReportsAnEmptyPartId()
    {
        WorkshopLoadoutResolver.Result result = Resolve(("Frame", "   "));

        Assert.True(result.HasRejections);
        Assert.Contains("empty", result.Rejected[0]);
        Assert.Empty(result.Parts);
    }

    [Fact]
    public void Resolve_RejectsAPartWithInvalidData()
    {
        var broken = new WorkshopPartDefinition
        {
            Id = "core_broken",
            DisplayName = "",          // HasValidData requires a display name.
            Slot = MechPartSlot.Core,
            PreviewColor = "not-a-colour"
        };

        var saved = new Dictionary<string, string> { ["Core"] = "core_broken" };
        WorkshopLoadoutResolver.Result result =
            WorkshopLoadoutResolver.Resolve(saved, _ => broken);

        Assert.True(result.HasRejections);
        Assert.Contains("invalid part data", result.Rejected[0]);
        Assert.Empty(result.Parts);
    }

    [Fact]
    public void Resolve_TreatsMissingInputAsAnEmptyBuild()
    {
        Assert.Empty(WorkshopLoadoutResolver.Resolve(null, WorkshopCatalog.FindById).Parts);
        Assert.Empty(WorkshopLoadoutResolver.Resolve(new Dictionary<string, string>(), null).Parts);
        Assert.False(WorkshopLoadoutResolver.Resolve(null, WorkshopCatalog.FindById).HasRejections);
    }

    [Fact]
    public void Resolve_AcceptsTheDefaultSavedBuildUnchanged()
    {
        WorkshopLoadoutData data = WorkshopLoadoutCodec.CreateDefault();

        WorkshopLoadoutResolver.Result result =
            WorkshopLoadoutResolver.Resolve(data.EquippedPartIds, WorkshopCatalog.FindById);

        Assert.False(result.HasRejections);
        Assert.Equal(2, result.Parts.Count);
        Assert.Equal("frame_starter", result.Parts[MechPartSlot.Frame].Id);
        Assert.Equal("mobility_walker", result.Parts[MechPartSlot.Mobility].Id);
    }
}
