using GameFab;
using NUnit.Framework;

public sealed class OptionsTests
{
    private static GameFabOptions Valid() =>
        new GameFabOptions { TitleId = "AB12CD34", ApiAddress = "https://api.example.test" };

    [Test]
    public void Complete_options_have_no_problem() => Assert.That(Valid().FindProblem(), Is.Null);

    [TestCase("https://api.example.test/base/")]
    [TestCase("http://localhost:8080")]
    [TestCase("http://127.0.0.1:8080")]
    public void These_addresses_are_accepted(string address)
    {
        var options = Valid();
        options.ApiAddress = address;
        Assert.That(options.FindProblem(), Is.Null);
    }

    [TestCase("")]
    [TestCase("api.example.test")]
    [TestCase("ftp://api.example.test")]
    [TestCase("http://api.example.test")]
    [TestCase("http://localhost.example.test")]
    [TestCase("https://user:word@api.example.test")]
    [TestCase("https://api.example.test?a=b")]
    public void These_addresses_are_refused(string address)
    {
        var options = Valid();
        options.ApiAddress = address;
        Assert.That(options.FindProblem(), Is.Not.Null);
    }

    [TestCase("")]
    [TestCase("AB12CD3")]
    [TestCase("AB12CD34\n")]
    [TestCase("gfs_abcd")]
    public void These_title_ids_are_refused(string titleId)
    {
        var options = Valid();
        options.TitleId = titleId;
        Assert.That(options.FindProblem(), Is.Not.Null);
    }

    [TestCase("")]
    [TestCase("Production")]
    [TestCase(null)]
    public void These_environments_are_refused(string environment)
    {
        var options = Valid();
        options.Environment = environment;
        Assert.That(options.FindProblem(), Is.Not.Null);
    }
}
