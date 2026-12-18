using KeyMixer.Core.Models;
using KeyMixer.Core.Text;
using Xunit;

namespace KeyMixer.Tests.Text;

public sealed class CaseConverterTests
{
    [Fact]
    public void NextCase_CyclesThroughAllFourModes()
    {
        var (step1, m1) = CaseConverter.NextCase("привет мир");
        Assert.Equal("ПРИВЕТ МИР", step1);
        Assert.Equal(CaseMode.Upper, m1);

        var (step2, m2) = CaseConverter.NextCase(step1, m1);
        Assert.Equal("Привет мир", step2);
        Assert.Equal(CaseMode.Sentence, m2);

        var (step3, m3) = CaseConverter.NextCase(step2, m2);
        Assert.Equal("Привет Мир", step3);
        Assert.Equal(CaseMode.Title, m3);

        var (step4, m4) = CaseConverter.NextCase(step3, m3);
        Assert.Equal("привет мир", step4);
        Assert.Equal(CaseMode.Lower, m4);
    }

    [Fact]
    public void InvertCase_InvertsEveryLetter()
    {
        Assert.Equal("Привет", CaseConverter.InvertCase("пРИВЕТ"));
        Assert.Equal("hELLO", CaseConverter.InvertCase("Hello"));
    }
}
