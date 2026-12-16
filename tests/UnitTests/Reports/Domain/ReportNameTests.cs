using Reports.Domain.Names;

namespace UnitTests.Reports.Domain;

/// <summary>Spec reports/001 R-3: names compare without case and extra spaces.</summary>
public sealed class ReportNameTests
{
    [Fact]
    public void Key_IgnoresCase_AndRunsOfSpaces()
    {
        var report = ReportName.Create("  CLASS  Корпус замка 2800 CP (тех. пакування) (шт.) ").Value;

        Assert.Equal("CLASS  Корпус замка 2800 CP (тех. пакування) (шт.)", report.Text);
        Assert.Equal("class корпус замка 2800 cp (тех. пакування) (шт.)", report.Key);
        Assert.Equal(report.Key, ReportName.KeyOf("class Корпус замка 2800 cp (тех. пакування) (шт.)"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Blank_IsRefused(string? text) => Assert.True(ReportName.Create(text).IsFailure);

    [Fact]
    public void TooLong_IsRefused() =>
        Assert.True(ReportName.Create(new string('а', ReportName.MaxLength + 1)).IsFailure);
}
