// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;

namespace System.Windows;

[Collection("Sequential")]
public class PortableClipboardServiceTests
{
    [Fact]
    public void ClearKeepsManagedStateAuthoritativeOverStaleNativeText()
    {
        if (!PortableClipboardService.IsEnabled)
        {
            return;
        }

        // The native clipboard ignores the clear request and keeps reporting its old text.
        using var registration = PortableClipboardService.Register(
            () => "stale native text",
            _ => { });

        Clipboard.Clear();

        PortableClipboardService.TryGetDataObject(out IDataObject? dataObject).Should().BeTrue();
        dataObject.Should().BeNull();
        Clipboard.ContainsText().Should().BeFalse();
        Clipboard.GetText().Should().BeEmpty();
    }

    [Fact]
    public void SetFileDropListClearsNativeTextMirror()
    {
        if (!PortableClipboardService.IsEnabled)
        {
            return;
        }

        string? nativeText = "native text";
        var writes = new List<string?>();
        using var registration = PortableClipboardService.Register(
            () => nativeText,
            text =>
            {
                writes.Add(text);
                nativeText = text;
            });
        var fileDropList = new StringCollection
        {
            "/tmp/portable-alpha.txt",
            "/tmp/portable-beta.txt"
        };

        PortableClipboardService.TrySetFileDropList(fileDropList).Should().BeTrue();

        writes.Should().ContainSingle().Which.Should().BeNull();
        Clipboard.ContainsText().Should().BeFalse();
        Clipboard.GetText().Should().BeEmpty();
        Clipboard.ContainsFileDropList().Should().BeTrue();
        var roundTripFileDropList = Clipboard.GetFileDropList();
        roundTripFileDropList.Count.Should().Be(2);
        roundTripFileDropList[0].Should().Be("/tmp/portable-alpha.txt");
        roundTripFileDropList[1].Should().Be("/tmp/portable-beta.txt");
    }

    [Fact]
    public void ExternalNativeTextReplacesManagedState()
    {
        if (!PortableClipboardService.IsEnabled)
        {
            return;
        }

        string? nativeText = null;
        using var registration = PortableClipboardService.Register(
            () => nativeText,
            text => nativeText = text);

        Clipboard.SetText("managed text");
        IDataObject? managed = Clipboard.GetDataObject();
        Clipboard.IsCurrent(managed!).Should().BeTrue();

        nativeText = "external text";
        Clipboard.IsCurrent(managed!).Should().BeFalse();
        Clipboard.GetText().Should().Be("external text");

        nativeText = "second external text";
        Clipboard.GetText().Should().Be("second external text");

        // Another application replaced the text with content that has no text representation.
        nativeText = null;
        Clipboard.ContainsText().Should().BeFalse();

        Clipboard.Clear();
        nativeText = "external text after clear";
        Clipboard.GetText().Should().Be("external text after clear");
    }

    [Fact]
    public void UnchangedNativeTextKeepsManagedFormats()
    {
        if (!PortableClipboardService.IsEnabled)
        {
            return;
        }

        string? nativeText = null;
        using var registration = PortableClipboardService.Register(
            () => nativeText,
            // Native clipboards may normalize the text they are given.
            text => nativeText = text?.Replace("\r\n", "\n"));

        var payload = new object();
        var dataObject = new DataObject();
        dataObject.SetData(DataFormats.UnicodeText, "line 1\r\nline 2");
        dataObject.SetData("PortableCustomFormat", payload);
        Clipboard.SetDataObject(dataObject);

        Clipboard.GetText().Should().Be("line 1\r\nline 2");
        Clipboard.GetDataObject()!.GetData("PortableCustomFormat").Should().BeSameAs(payload);
    }

    [Fact]
    public void UnavailableNativeClipboardKeepsManagedState()
    {
        if (!PortableClipboardService.IsEnabled)
        {
            return;
        }

        using var registration = PortableClipboardService.Register(() => null, _ => { });

        Clipboard.SetText("managed text");
        Clipboard.GetText().Should().Be("managed text");
    }
}
