using KeyMixer.Core.Models;
using KeyMixer.Core.Text;
using Xunit;

namespace KeyMixer.Tests.Text;

public sealed class TransliteratorTests
{
    [Theory]
    [InlineData("Привет мир", TranslitDirection.RuToEn, "Privet mir")]
    [InlineData("Москва", TranslitDirection.Auto, "Moskva")]
    [InlineData("Щука", TranslitDirection.RuToEn, "Shchuka")]
    [InlineData("Privet mir", TranslitDirection.EnToRu, "Привет мир")]
    [InlineData("Moskva", TranslitDirection.Auto, "Москва")]
    public void Transliterate_ConvertsPreservingCase(string input, TranslitDirection dir, string expected)
    {
        Assert.Equal(expected, Transliterator.Transliterate(input, dir));
    }
}
