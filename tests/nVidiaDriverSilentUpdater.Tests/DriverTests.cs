using System;
using nVidiaDriverSilentUpdater.Core;
using nVidiaDriverSilentUpdater.Driver;
using Xunit;

namespace nVidiaDriverSilentUpdater.Tests
{
    public class DriverTests
    {
        [Theory]
        [InlineData("32.0.16.2147", "621.47")]
        [InlineData("32.0.16.2101", "621.01")]
        [InlineData("31.0.15.5222", "552.22")]
        [InlineData("27.21.14.6589", "465.89")]
        public void ReadsWindowsVersions(string windows, string expected) =>
            Assert.Equal(expected, DriverVersion.Show(DriverVersion.FromWindows(windows)));

        [Fact]
        public void RejectsOtherVersions()
        {
            Assert.Null(DriverVersion.FromWindows(null));
            Assert.Null(DriverVersion.FromWindows("1.2"));
            Assert.Null(DriverVersion.Parse("latest"));
        }

        [Fact]
        public void ComparesVersionsAsNumbers()
        {
            Assert.True(DriverVersion.Parse("621.47") > DriverVersion.FromWindows("32.0.16.2109"));
            Assert.Equal(DriverVersion.Parse("621.47"), DriverVersion.FromWindows("32.0.16.2147"));
        }

        private const string Products = @"<?xml version=""1.0"" encoding=""utf-8""?>
<LookupValueSearch><LookupValues>
  <LookupValue ParentID=""127""><Name>GeForce RTX 4070</Name><Value>1015</Value></LookupValue>
  <LookupValue ParentID=""129""><Name>GeForce RTX 4070 Laptop GPU</Name><Value>1005</Value></LookupValue>
  <LookupValue ParentID=""101""><Name>GeForce GTX 1060</Name><Value>817</Value></LookupValue>
  <LookupValue ParentID=""130""><Name>NVIDIA TITAN RTX</Name><Value>866</Value></LookupValue>
</LookupValues></LookupValueSearch>";

        [Theory]
        [InlineData("GeForce RTX 4070 Laptop GPU", "1005")]
        [InlineData("GeForce RTX 4070", "1015")]
        [InlineData("GeForce GTX 1060 6GB", "817")]
        [InlineData("GeForce GTX 1060 with Max-Q Design", "817")]
        [InlineData("TITAN RTX", "866")]
        public void FindsTheProduct(string gpu, string id) => Assert.Equal(id, Assert.Single(Catalog.FindProducts(Products, gpu)).ProductId);

        [Fact]
        public void UnknownCardHasNoProduct() => Assert.Empty(Catalog.FindProducts(Products, "GeForce RTX 4070 Ti"));

        [Fact]
        public void AsksForTheRightWindows()
        {
            var product = new Product { SeriesId = "129", ProductId = "1005" };
            Assert.Contains("psid=129&pfid=1005&osID=135&", Catalog.BuildQuery(product, 26100));
            Assert.Contains("&osID=57&", Catalog.BuildQuery(product, 19045));
        }

        private static string Answer(string url) => @"{ ""Success"": ""1"", ""IDS"": [ { ""downloadInfo"": { ""Version"": ""621.47"",
            ""DownloadURL"": """ + url + @""", ""DetailsURL"": ""https%3A%2F%2Fwww.nvidia.com%2Fen-us%2Fdrivers%2Fdetails%2F1%2F"" } } ] }";

        [Fact]
        public void ReadsTheAnswer()
        {
            var release = Catalog.ParseDrivers(Json.ParseObject(Answer("https://us.download.nvidia.com/Windows/621.47/621.47.exe")));
            Assert.Equal(new Version(621, 47), release.Version);
            Assert.Equal("https://us.download.nvidia.com/Windows/621.47/621.47.exe", release.DownloadUrl);
            Assert.Equal("https://www.nvidia.com/en-us/drivers/details/1/", release.PageUrl);
        }

        [Fact]
        public void EmptyAnswerHasNoDriver() => Assert.Null(Catalog.ParseDrivers(Json.ParseObject(@"{ ""Success"": ""0"", ""IDS"": [] }")));

        [Theory]
        [InlineData("http://us.download.nvidia.com/a.exe")]
        [InlineData("https://us.download.nvidia.com.example.org/a.exe")]
        [InlineData("https://fakenvidia.com/a.exe")]
        [InlineData("file:///C:/a.exe")]
        public void RefusesOtherAddresses(string url)
        {
            Assert.False(Catalog.IsNvidiaUrl(url));
            Assert.Null(Catalog.ParseDrivers(Json.ParseObject(Answer(url))));
        }

        [Theory]
        [InlineData("CN=NVIDIA Corporation, OU=IT-MIS, O=NVIDIA Corporation, L=Santa Clara, S=California, C=US", true)]
        [InlineData("CN=NVIDIA Corporation, O=Someone Else, C=US", false)]
        [InlineData("CN=Test, O=Not NVIDIA Corporation, C=US", false)]
        [InlineData(null, false)]
        public void RecognizesTheSigner(string subject, bool expected) => Assert.Equal(expected, Signature.IsNvidiaSubject(subject));

        [Fact]
        public void ProgressSurvivesThePipe()
        {
            var sent = new DriverProgress { Stage = Stage.Failed, Value = -5, Total = 874, Detail = "a|b\r\nc" };
            var received = DriverProgress.Parse(sent.Compose()).Value;
            Assert.Equal(Stage.Failed, received.Stage);
            Assert.Equal(-5, received.Value);
            Assert.Equal(874, received.Total);
            Assert.Equal("a|b  c", received.Detail);
            Assert.True(received.IsEnd);
            Assert.Null(DriverProgress.Parse("nonsense"));
        }
    }
}
