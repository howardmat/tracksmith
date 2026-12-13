using System.Diagnostics;
using Shouldly;
using Xunit;

namespace Tracksmith.Core.Tests;

public class RenamePlannerTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.DirectorySeparatorChar.ToString(), "music"));

    private static readonly NameTemplate TrackAndTitle = Template(Tag(TagField.TrackNumber), Text(" "), Tag(TagField.Title));

    private static readonly NameTemplate ArtistAndAlbum = Template(Tag(TagField.Artist), Text(" - "), Tag(TagField.Album));

    private static LiteralSegment Text(string text) => new(text);

    private static PlaceholderSegment Tag(TagField field) => new(field);

    private static NameTemplate Template(params TemplateSegment[] segments) => new(segments);

    private static AudioTags Tags(int track, string? title) => new()
    {
        Artist = "Halden Moor",
        Album = "Low Tide Atlas",
        TrackNumber = track,
        Title = title,
    };

    private static AudioFile File(string folder, string name, AudioTags tags) => new(Path.Combine(folder, name), name, tags);

    private static ScannedFolder Folder(string path, IEnumerable<AudioFile> files, params string[] otherNames) =>
        new(path, [.. files], otherNames);

    private static ScanResult Scan(params ScannedFolder[] folders) => new(Root, folders, []);

    private static RenamePlan PlanFiles(NameTemplate template, params ScannedFolder[] folders) =>
        RenamePlanner.Plan(Scan(folders), template, null);

    private static IEnumerable<RenameItem> Files(RenamePlan plan) => plan.Items.Where(i => i.Kind == RenameItemKind.File);

    private static IEnumerable<RenameItem> Folders(RenamePlan plan) => plan.Items.Where(i => i.Kind == RenameItemKind.Folder);

    private static int AlertCount(RenamePlan plan, RenameAlertKind kind) => plan.Alerts.SingleOrDefault(a => a.Kind == kind)?.Count ?? 0;

    [Fact]
    public void N2_files_keep_their_extension()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Harbour Lights")), File(Root, "b.MP3", Tags(2, "Salt Roads"))]);

        var plan = PlanFiles(TrackAndTitle, folder);

        Files(plan).Select(i => i.ProposedName).ShouldBe(["01 Harbour Lights.flac", "02 Salt Roads.MP3"]);
    }

    [Fact]
    public void An_item_carries_its_path_current_name_and_parent()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Harbour Lights"))]);

        var item = PlanFiles(TrackAndTitle, folder).Items.Single();

        item.Kind.ShouldBe(RenameItemKind.File);
        item.Path.ShouldBe(Path.Combine(Root, "a.flac"));
        item.CurrentName.ShouldBe("a.flac");
        item.ParentPath.ShouldBe(Root);
        item.Note.ShouldBe(RenameNote.None);
    }

    [Fact]
    public void Edited_file_name_replaces_the_rendered_one_and_keeps_the_extension()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Harbour Lights")), File(Root, "b.flac", Tags(2, "Low Tide"))]);
        var edits = new Dictionary<string, string> { [Path.Combine(Root, "a.flac")] = "My own name" };

        var plan = RenamePlanner.Plan(Scan(folder), TrackAndTitle, null, edits);

        Files(plan).Select(i => i.ProposedName).ShouldBe(["My own name.flac", "02 Low Tide.flac"]);
    }

    [Fact]
    public void Edited_file_name_that_clashes_with_a_sibling_is_numbered_and_alerted()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Harbour Lights")), File(Root, "b.flac", Tags(2, "Low Tide"))]);
        var edits = new Dictionary<string, string> { [Path.Combine(Root, "b.flac")] = "01 Harbour Lights" };

        var plan = RenamePlanner.Plan(Scan(folder), TrackAndTitle, null, edits);

        Files(plan).Select(i => i.ProposedName).ShouldBe(["01 Harbour Lights.flac", "01 Harbour Lights (2).flac"]);
        Files(plan).Select(i => i.Note).ShouldBe([RenameNote.None, RenameNote.Numbered]);
        plan.Alerts.ShouldContain(new RenameAlert(RenameAlertKind.DuplicateFileNames, 1));
    }

    [Fact]
    public void Edited_file_name_that_clashes_with_an_unrelated_file_in_the_folder_is_numbered()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Harbour Lights"))], "cover.jpg", "Taken.flac");
        var edits = new Dictionary<string, string> { [Path.Combine(Root, "a.flac")] = "Taken" };

        var plan = RenamePlanner.Plan(Scan(folder), TrackAndTitle, null, edits);

        Files(plan).Single().ProposedName.ShouldBe("Taken (2).flac");
    }

    [Fact]
    public void Edited_name_is_made_safe_like_a_rendered_one()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Harbour Lights"))]);
        var edits = new Dictionary<string, string> { [Path.Combine(Root, "a.flac")] = "AC/DC: Live?" };

        var plan = RenamePlanner.Plan(Scan(folder), TrackAndTitle, null, edits);

        Files(plan).Single().ProposedName.ShouldBe("AC_DC_ Live_.flac");
    }

    [Fact]
    public void Edit_that_leaves_no_usable_name_is_ignored()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Harbour Lights"))]);
        var edits = new Dictionary<string, string> { [Path.Combine(Root, "a.flac")] = "  . " };

        var plan = RenamePlanner.Plan(Scan(folder), TrackAndTitle, null, edits);

        Files(plan).Single().ProposedName.ShouldBe("01 Harbour Lights.flac");
    }

    [Fact]
    public void Edit_rescues_a_file_that_lacked_tags()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, null))]);
        var edits = new Dictionary<string, string> { [Path.Combine(Root, "a.flac")] = "Hand named" };

        var plan = RenamePlanner.Plan(Scan(folder), TrackAndTitle, null, edits);

        Files(plan).Single().ProposedName.ShouldBe("Hand named.flac");
        plan.Alerts.ShouldBeEmpty();
    }

    [Fact]
    public void Edited_folder_name_replaces_the_rendered_one()
    {
        var album = Path.Combine(Root, "album");
        var folder = Folder(album, [File(album, "a.flac", Tags(1, "Harbour Lights"))]);
        var edits = new Dictionary<string, string> { [album] = "Best of" };

        var plan = RenamePlanner.Plan(Scan(folder), TrackAndTitle, ArtistAndAlbum, edits);

        plan.Items.Single(i => i.Kind == RenameItemKind.Folder).ProposedName.ShouldBe("Best of");
    }

    [Fact]
    public void D3_two_files_with_the_same_name_number_the_second_and_raise_one_alert()
    {
        var folder = Folder(Root,
        [
            File(Root, "a.flac", Tags(1, "Harbour Lights")),
            File(Root, "b.flac", Tags(1, "Harbour Lights")),
        ]);

        var plan = PlanFiles(TrackAndTitle, folder);

        Files(plan).Select(i => i.ProposedName).ShouldBe(["01 Harbour Lights.flac", "01 Harbour Lights (2).flac"]);
        Files(plan).Select(i => i.Note).ShouldBe([RenameNote.None, RenameNote.Numbered]);
        plan.Alerts.ShouldBe([new RenameAlert(RenameAlertKind.DuplicateFileNames, 1)]);
    }

    [Fact]
    public void D1_names_that_differ_only_in_case_collide()
    {
        var folder = Folder(Root, [File(Root, "x.mp3", Tags(1, "Intro")), File(Root, "y.mp3", Tags(2, "intro"))]);

        var plan = PlanFiles(Template(Tag(TagField.Title)), folder);

        Files(plan).Select(i => i.ProposedName).ShouldBe(["Intro.mp3", "intro (2).mp3"]);
    }

    [Fact]
    public void D2_a_clash_with_an_existing_non_audio_file_is_numbered()
    {
        var folder = Folder(Root, [File(Root, "a.jpg.flac", Tags(1, "cover"))], "cover.flac");

        var plan = PlanFiles(Template(Tag(TagField.Title)), folder);

        Files(plan).Single().ProposedName.ShouldBe("cover (2).flac");
    }

    [Fact]
    public void D2_files_in_different_folders_do_not_collide()
    {
        var other = Path.Combine(Root, "B");
        var plan = PlanFiles(
            Template(Tag(TagField.Title)),
            Folder(Root, [File(Root, "a.flac", Tags(1, "Song"))]),
            Folder(other, [File(other, "b.flac", Tags(1, "Song"))]));

        Files(plan).Select(i => i.ProposedName).ShouldBe(["Song.flac", "Song.flac"]);
        plan.Alerts.ShouldBeEmpty();
    }

    [Fact]
    public void D2_a_file_that_already_has_its_proposed_name_keeps_it_and_the_other_is_numbered()
    {
        var folder = Folder(Root,
        [
            File(Root, "a.flac", Tags(1, "Song")),
            File(Root, "Song.flac", Tags(1, "Song")),
        ]);

        var plan = PlanFiles(Template(Tag(TagField.Title)), folder);

        var items = Files(plan).ToDictionary(i => i.CurrentName);
        items["Song.flac"].IsUnchanged.ShouldBeTrue();
        items["a.flac"].ProposedName.ShouldBe("Song (2).flac");
    }

    [Fact]
    public void D2_names_swapped_between_two_files_are_not_a_clash()
    {
        var folder = Folder(Root, [File(Root, "02 B.flac", Tags(1, "A")), File(Root, "01 A.flac", Tags(2, "B"))]);

        var plan = PlanFiles(TrackAndTitle, folder);

        Files(plan).Select(i => i.ProposedName).ShouldBe(["01 A.flac", "02 B.flac"]);
        plan.Alerts.ShouldBeEmpty();
    }

    [Fact]
    public void D4_a_literal_only_pattern_numbers_every_file_after_the_first_and_raises_no_tag_alert()
    {
        var folder = Folder(Root, [File(Root, "a.mp3", new AudioTags()), File(Root, "b.mp3", new AudioTags()), File(Root, "c.mp3", new AudioTags())]);

        var plan = PlanFiles(Template(Text("file name")), folder);

        Files(plan).Select(i => i.ProposedName).ShouldBe(["file name.mp3", "file name (2).mp3", "file name (3).mp3"]);
        plan.Alerts.ShouldBe([new RenameAlert(RenameAlertKind.DuplicateFileNames, 2)]);
    }

    [Fact]
    public void T2_a_file_missing_a_tag_keeps_its_name_and_names_the_missing_field()
    {
        var folder = Folder(Root, [File(Root, "tcl_nf_03.mp3", Tags(3, null))]);

        var item = PlanFiles(TrackAndTitle, folder).Items.Single();

        item.ProposedName.ShouldBe("tcl_nf_03.mp3");
        item.IsUnchanged.ShouldBeTrue();
        item.Note.ShouldBe(RenameNote.MissingTags);
        item.MissingFields.ShouldBe([TagField.Title]);
    }

    [Fact]
    public void T2_files_missing_tags_raise_one_alert_with_their_count()
    {
        var folder = Folder(Root,
        [
            File(Root, "a.mp3", Tags(1, null)),
            File(Root, "b.mp3", Tags(2, "Fine")),
            File(Root, "c.mp3", Tags(3, null)),
        ]);

        PlanFiles(TrackAndTitle, folder).Alerts.ShouldBe([new RenameAlert(RenameAlertKind.MissingTags, 2)]);
    }

    [Fact]
    public void T2_a_file_that_keeps_its_name_still_blocks_that_name_for_others()
    {
        var folder = Folder(Root, [File(Root, "01 Song.mp3", Tags(1, null)), File(Root, "z.mp3", new AudioTags { TrackNumber = 1, Title = "Song" })]);

        var plan = PlanFiles(TrackAndTitle, folder);

        Files(plan).Single(i => i.CurrentName == "z.mp3").ProposedName.ShouldBe("01 Song (2).mp3");
    }

    [Fact]
    public void T3_a_pattern_without_placeholders_never_raises_a_tag_alert()
    {
        var folder = Folder(Root, [File(Root, "a.mp3", new AudioTags())]);

        var plan = PlanFiles(Template(Text("track")), folder);

        plan.Alerts.ShouldBeEmpty();
        Files(plan).Single().Note.ShouldBe(RenameNote.None);
    }

    [Fact]
    public void N6_a_pattern_that_comes_out_empty_keeps_the_current_name_and_is_flagged()
    {
        var folder = Folder(Root, [File(Root, "a.mp3", Tags(1, "..."))]);

        var plan = PlanFiles(Template(Tag(TagField.Title)), folder);

        var item = plan.Items.Single();
        item.IsUnchanged.ShouldBeTrue();
        item.Note.ShouldBe(RenameNote.EmptyName);
        plan.Alerts.ShouldBe([new RenameAlert(RenameAlertKind.EmptyNames, 1)]);
    }

    [Fact]
    public void E5_an_item_whose_proposed_name_equals_the_current_name_is_unchanged()
    {
        var folder = Folder(Root, [File(Root, "01 Harbour Lights.flac", Tags(1, "Harbour Lights")), File(Root, "x.flac", Tags(2, "Salt Roads"))]);

        var plan = PlanFiles(TrackAndTitle, folder);

        Files(plan).Select(i => i.IsUnchanged).ShouldBe([true, false]);
        plan.Changes.Select(i => i.CurrentName).ShouldBe(["x.flac"]);
        plan.Alerts.ShouldBeEmpty();
    }

    [Fact]
    public void E5_a_case_only_difference_is_a_change()
    {
        var folder = Folder(Root, [File(Root, "01 harbour lights.flac", Tags(1, "Harbour Lights"))]);

        PlanFiles(TrackAndTitle, folder).Items.Single().IsUnchanged.ShouldBeFalse();
    }

    [Fact]
    public void F3_a_null_folder_template_plans_no_folders()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Song"))]);

        Folders(PlanFiles(TrackAndTitle, folder)).ShouldBeEmpty();
    }

    [Fact]
    public void F1_the_working_folder_is_renamed_when_it_holds_audio_files()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Song"))]);

        var item = Folders(RenamePlanner.Plan(Scan(folder), TrackAndTitle, ArtistAndAlbum)).Single();

        item.Path.ShouldBe(Root);
        item.CurrentName.ShouldBe("music");
        item.ProposedName.ShouldBe("Halden Moor - Low Tide Atlas");
    }

    [Fact]
    public void F1_a_folder_without_audio_files_is_not_renamed()
    {
        var album = Path.Combine(Root, "Album");
        var plan = RenamePlanner.Plan(
            Scan(Folder(Root, [], "Album"), Folder(album, [File(album, "a.flac", Tags(1, "Song"))])),
            TrackAndTitle,
            ArtistAndAlbum);

        Folders(plan).Select(i => i.Path).ShouldBe([album]);
    }

    [Fact]
    public void Each_folder_comes_before_its_files()
    {
        var album = Path.Combine(Root, "Album");
        var plan = RenamePlanner.Plan(
            Scan(Folder(Root, [File(Root, "a.flac", Tags(1, "Song"))], "Album"), Folder(album, [File(album, "b.flac", Tags(1, "Song"))])),
            TrackAndTitle,
            ArtistAndAlbum);

        plan.Items.Select(i => i.CurrentName).ShouldBe(["music", "a.flac", "Album", "b.flac"]);
    }

    [Fact]
    public void F2_a_folder_uses_the_second_file_when_the_first_lacks_tags()
    {
        var folder = Folder(Root,
        [
            File(Root, "a.flac", new AudioTags { Title = "No album" }),
            File(Root, "b.flac", Tags(2, "Has album")),
        ]);

        var item = Folders(RenamePlanner.Plan(Scan(folder), TrackAndTitle, ArtistAndAlbum)).Single();

        item.ProposedName.ShouldBe("Halden Moor - Low Tide Atlas");
        item.Note.ShouldBe(RenameNote.None);
    }

    [Fact]
    public void F2_the_first_usable_file_in_order_supplies_the_folder_tags()
    {
        var other = new AudioTags { Artist = "Other", Album = "Other Album" };
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Song")), File(Root, "b.flac", other)]);

        Folders(RenamePlanner.Plan(Scan(folder), TrackAndTitle, ArtistAndAlbum)).Single().ProposedName.ShouldBe("Halden Moor - Low Tide Atlas");
    }

    [Fact]
    public void F2_a_folder_with_no_tagged_files_keeps_its_name_and_raises_an_alert()
    {
        var folder = Folder(Root, [File(Root, "a.wav", new AudioTags())]);

        var plan = RenamePlanner.Plan(Scan(folder), Template(Text("x")), ArtistAndAlbum);

        var item = Folders(plan).Single();
        item.IsUnchanged.ShouldBeTrue();
        item.Note.ShouldBe(RenameNote.NoTaggedFiles);
        item.MissingFields.ShouldBe([TagField.Artist, TagField.Album]);
        plan.Alerts.ShouldBe([new RenameAlert(RenameAlertKind.FoldersWithoutTags, 1)]);
    }

    [Fact]
    public void T3_a_literal_only_folder_pattern_raises_no_tag_alert()
    {
        var folder = Folder(Root, [File(Root, "a.wav", new AudioTags())]);

        var plan = RenamePlanner.Plan(Scan(folder), Template(Text("x")), Template(Text("Album")));

        Folders(plan).Single().ProposedName.ShouldBe("Album");
        plan.Alerts.ShouldBeEmpty();
    }

    [Fact]
    public void F3_file_names_do_not_depend_on_the_folder_pattern()
    {
        var folder = Folder(Root, [File(Root, "a.flac", Tags(1, "Song"))]);

        var withFolders = RenamePlanner.Plan(Scan(folder), TrackAndTitle, ArtistAndAlbum);

        Files(withFolders).Single().ProposedName.ShouldBe(Files(PlanFiles(TrackAndTitle, folder)).Single().ProposedName);
    }

    [Fact]
    public void D2_sibling_folders_that_would_share_a_name_are_numbered_and_raise_an_alert()
    {
        var one = Path.Combine(Root, "One");
        var two = Path.Combine(Root, "Two");
        var plan = RenamePlanner.Plan(
            Scan(
                Folder(Root, [], "One", "Two"),
                Folder(one, [File(one, "a.flac", Tags(1, "Song"))]),
                Folder(two, [File(two, "b.flac", Tags(1, "Song"))])),
            TrackAndTitle,
            ArtistAndAlbum);

        Folders(plan).Select(i => i.ProposedName).ShouldBe(["Halden Moor - Low Tide Atlas", "Halden Moor - Low Tide Atlas (2)"]);
        AlertCount(plan, RenameAlertKind.DuplicateFolderNames).ShouldBe(1);
    }

    [Fact]
    public void D2_a_folder_name_clashing_with_an_existing_sibling_entry_is_numbered()
    {
        var one = Path.Combine(Root, "One");
        var plan = RenamePlanner.Plan(
            Scan(Folder(Root, [], "One", "Halden Moor - Low Tide Atlas"), Folder(one, [File(one, "a.flac", Tags(1, "Song"))])),
            TrackAndTitle,
            ArtistAndAlbum);

        Folders(plan).Single().ProposedName.ShouldBe("Halden Moor - Low Tide Atlas (2)");
    }

    [Fact]
    public void D2_sibling_folders_swapping_names_are_not_a_clash()
    {
        var a = Path.Combine(Root, "B Album");
        var b = Path.Combine(Root, "A Album");
        var plan = RenamePlanner.Plan(
            Scan(
                Folder(Root, [], "B Album", "A Album"),
                Folder(a, [File(a, "x.flac", new AudioTags { Album = "A Album" })]),
                Folder(b, [File(b, "y.flac", new AudioTags { Album = "B Album" })])),
            Template(Text("t")),
            Template(Tag(TagField.Album)));

        Folders(plan).Select(i => i.ProposedName).ShouldBe(["A Album", "B Album"]);
        plan.Alerts.ShouldBeEmpty();
    }

    [Fact]
    public void D2_a_kept_sibling_folder_keeps_its_name_taken()
    {
        var one = Path.Combine(Root, "One");
        var kept = Path.Combine(Root, "Album X");
        var plan = RenamePlanner.Plan(
            Scan(
                Folder(Root, [], "One", "Album X"),
                Folder(one, [File(one, "a.flac", new AudioTags { Album = "Album X" })]),
                Folder(kept, [File(kept, "b.flac", new AudioTags())])),
            Template(Text("t")),
            Template(Tag(TagField.Album)));

        Folders(plan).Single(i => i.CurrentName == "One").ProposedName.ShouldBe("Album X (2)");
    }

    [Fact]
    public void Alerts_are_listed_in_a_fixed_order_and_only_when_they_apply()
    {
        var album = Path.Combine(Root, "Album");
        var plan = RenamePlanner.Plan(
            Scan(
                Folder(Root, [File(Root, "a.mp3", Tags(1, null)), File(Root, "b.mp3", Tags(1, "S")), File(Root, "c.mp3", Tags(1, "S"))], "Album"),
                Folder(album, [File(album, "d.mp3", new AudioTags { Title = "x", TrackNumber = 1 })])),
            TrackAndTitle,
            ArtistAndAlbum);

        plan.Alerts.Select(a => a.Kind).ShouldBe([RenameAlertKind.DuplicateFileNames, RenameAlertKind.MissingTags, RenameAlertKind.FoldersWithoutTags]);
    }

    [Fact]
    public void An_empty_scan_gives_an_empty_plan()
    {
        var plan = RenamePlanner.Plan(Scan(), TrackAndTitle, ArtistAndAlbum);

        plan.Items.ShouldBeEmpty();
        plan.Alerts.ShouldBeEmpty();
    }

    [Fact]
    public void Planning_ten_thousand_files_is_instant()
    {
        var folders = Enumerable.Range(0, 100).Select(f =>
        {
            var path = Path.Combine(Root, $"Album {f}");
            var files = Enumerable.Range(1, 100).Select(n => File(path, $"track{n}.flac", Tags(n % 40, $"Song {n % 60}")));
            return Folder(path, files, "cover.jpg");
        }).ToArray();
        var scan = Scan(folders);

        var timer = Stopwatch.StartNew();
        var plan = RenamePlanner.Plan(scan, TrackAndTitle, ArtistAndAlbum);
        timer.Stop();

        plan.Items.Count.ShouldBe(10_100);
        // A very loose bound: it only guards against accidentally quadratic planning.
        timer.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(2));
    }
}
