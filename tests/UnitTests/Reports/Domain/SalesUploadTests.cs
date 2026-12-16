using Reports.Domain.SalesUploads;

namespace UnitTests.Reports.Domain;

/// <summary>Spec reports/001 R-13: the queue of sales report files.</summary>
public sealed class SalesUploadTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 18, 0, 0, TimeSpan.Zero);
    private static readonly byte[] File = [0x50, 0x4B, 0x03, 0x04, 1, 2, 3];

    [Fact]
    public void NewUpload_WaitsWithItsFile()
    {
        var upload = SalesUpload.Create("  Sale Kedr.xlsx ", File, SalesUploadSource.Key, Now).Value;

        Assert.Equal(SalesUploadStatus.Queued, upload.Status);
        Assert.Equal("Sale Kedr.xlsx", upload.FileName);
        Assert.Equal(File.Length, upload.Size);
        Assert.Equal(SalesUploadSource.Key, upload.Source);
        Assert.Same(File, upload.Content);
        Assert.Equal(Now, upload.CreatedAt);
        Assert.NotEqual(Guid.Empty, upload.Id.Value);
    }

    [Fact]
    public void EmptyFileOrLongName_IsRefused()
    {
        Assert.True(SalesUpload.Create("a.xlsx", [], SalesUploadSource.Admin, Now).IsFailure);
        Assert.True(SalesUpload.Create(new string('x', 300), File, SalesUploadSource.Admin, Now).IsFailure);
    }

    [Fact]
    public void Done_KeepsTheResult_AndDropsTheFile()
    {
        var upload = Started();
        var result = new SalesUploadResult(
            [new SalesUploadMonth(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), false, 2)],
            2, 1, 2, 0, 1, 0, []);

        Assert.True(upload.Complete(result, Now.AddMinutes(1)).IsSuccess);

        Assert.Equal(SalesUploadStatus.Done, upload.Status);
        Assert.Equal(result, upload.Result);
        Assert.Null(upload.Content);
        Assert.Equal(Now.AddMinutes(1), upload.FinishedAt);
        Assert.True(upload.Complete(result, Now).IsFailure);
    }

    [Fact]
    public void Failed_KeepsTheReason_AndDropsTheFile()
    {
        var upload = Started();

        Assert.True(upload.Fail("У звіті немає періоду.", Now).IsSuccess);

        Assert.Equal(SalesUploadStatus.Failed, upload.Status);
        Assert.Equal("У звіті немає періоду.", upload.Error);
        Assert.Null(upload.Content);
        Assert.True(upload.Start(Now).IsFailure);
    }

    [Fact]
    public void Interrupted_WaitsAgain_UntilTheLastAttempt()
    {
        var upload = Started();
        for (var attempt = 1; attempt < SalesUploadErrors.MaxAttempts; attempt++)
        {
            Assert.True(upload.Interrupt(Now).IsSuccess);
            Assert.Equal(SalesUploadStatus.Queued, upload.Status);
            Assert.NotNull(upload.Content);
            Assert.True(upload.Start(Now).IsSuccess);
        }

        Assert.True(upload.Interrupt(Now).IsSuccess);
        Assert.Equal(SalesUploadStatus.Failed, upload.Status);
        Assert.Equal(SalesUploadErrors.InterruptedTooOften, upload.Error);
        Assert.Equal(SalesUploadErrors.MaxAttempts, upload.Attempts);
    }

    [Fact]
    public void OnlyAQueuedUpload_Starts()
    {
        var upload = SalesUpload.Create("a.xlsx", File, SalesUploadSource.Admin, Now).Value;

        Assert.True(upload.Interrupt(Now).IsFailure);
        Assert.True(upload.Start(Now).IsSuccess);
        Assert.Equal(1, upload.Attempts);
        Assert.True(upload.Start(Now).IsFailure);
    }

    private static SalesUpload Started()
    {
        var upload = SalesUpload.Create("a.xlsx", File, SalesUploadSource.Admin, Now).Value;
        upload.Start(Now);
        return upload;
    }
}
