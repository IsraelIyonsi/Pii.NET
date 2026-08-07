using PiiNet;

namespace PiiNet.Tests.Recognizers;

public sealed class IpMacRecognizerTests
{
    private static readonly PiiScanner IpScanner = new(RecognizerNames.Ip);
    private static readonly PiiScanner MacScanner = new(RecognizerNames.Mac);

    [Theory]
    [InlineData("192.168.0.1")]
    [InlineData("8.8.8.8")]
    [InlineData("255.255.255.255")]
    [InlineData("0.0.0.0")]
    [InlineData("197.210.64.12")]
    public void Detects_ipv4_at_high_confidence_when_ip_context_is_nearby(string ip)
    {
        var match = TestSupport.AssertSingle(IpScanner, $"client ip {ip} today", PiiType.IpAddress);
        Assert.Equal(ip, match.Value);
        Assert.Equal("v4", match.Metadata);
        Assert.Equal(PiiConfidence.High, match.Confidence);
    }

    [Theory]
    [InlineData("from 192.168.0.1 today")]
    [InlineData("value 8.8.8.8 seen")]
    public void Bare_ipv4_without_context_is_demoted_to_medium_confidence(string text)
    {
        var match = TestSupport.AssertSingle(IpScanner, text, PiiType.IpAddress);
        Assert.Equal("v4", match.Metadata);
        Assert.Equal(PiiConfidence.Medium, match.Confidence);
    }

    [Fact]
    public void Version_strings_are_structurally_ambiguous_and_match_only_at_medium()
    {
        var match = TestSupport.AssertSingle(IpScanner, "building app v1.2.3.4 for release", PiiType.IpAddress);
        Assert.Equal("1.2.3.4", match.Value);
        Assert.Equal(PiiConfidence.Medium, match.Confidence);
    }

    [Fact]
    public void Ipv4_before_sentence_punctuation_is_detected()
    {
        var match = TestSupport.AssertSingle(IpScanner, "the server is at 10.0.0.5.", PiiType.IpAddress);
        Assert.Equal("10.0.0.5", match.Value);
        Assert.Equal(PiiConfidence.High, match.Confidence);
    }

    [Theory]
    [InlineData("256.1.1.1")]
    [InlineData("300.1.1.1")]
    [InlineData("1.2.3.999")]
    [InlineData("1.2.3")]
    [InlineData("01.02.03.04")]
    [InlineData("1234.1.1.1")]
    public void Rejects_invalid_ipv4_shapes(string invalid)
    {
        TestSupport.AssertNone(IpScanner, $"from {invalid} today");
    }

    [Fact]
    public void Version_like_strings_with_five_octets_never_match()
    {
        TestSupport.AssertNone(IpScanner, "running build 1.2.3.4.5 today");
    }

    [Theory]
    [InlineData("2001:0db8:85a3:0000:0000:8a2e:0370:7334")]
    [InlineData("2001:db8::1")]
    [InlineData("::1")]
    [InlineData("fe80::a1b2:c3d4")]
    [InlineData("::")]
    [InlineData("fe80::")]
    [InlineData("2001:db8:0:0:0:0:0:1")]
    [InlineData("2606:4700:4700::1111")]
    [InlineData("::ffff:1.2.3.4")]
    public void Detects_ipv6_addresses(string ip)
    {
        var match = TestSupport.AssertSingle(IpScanner, $"host {ip} responded", PiiType.IpAddress);
        Assert.Equal(ip, match.Value);
        Assert.Equal("v6", match.Metadata);
        Assert.Equal(PiiConfidence.Medium, match.Confidence);
    }

    [Fact]
    public void Detects_an_ipv6_address_glued_to_a_following_hostname_label()
    {
        var match = TestSupport.AssertSingle(IpScanner, "endpoint fe80::1.example responded", PiiType.IpAddress);
        Assert.Equal("fe80::1", match.Value);
        Assert.Equal("v6", match.Metadata);
    }

    [Fact]
    public void Ipv4_mapped_ipv6_is_reported_once_as_ipv6()
    {
        var match = TestSupport.AssertSingle(IpScanner, "peer ::ffff:192.168.0.1 connected", PiiType.IpAddress);
        Assert.Equal("::ffff:192.168.0.1", match.Value);
        Assert.Equal("v6", match.Metadata);
    }

    [Theory]
    [InlineData("meeting at 12:30:45 sharp")]
    [InlineData("ratio 1:2:3")]
    [InlineData("2001:db8 alone")]
    public void Colon_sequences_that_are_not_ipv6_never_match(string text)
    {
        TestSupport.AssertNone(IpScanner, text);
    }

    [Theory]
    [InlineData("00:1A:2B:3C:4D:5E")]
    [InlineData("00-1a-2b-3c-4d-5e")]
    [InlineData("AA:BB:CC:DD:EE:FF")]
    public void Detects_mac_addresses_with_uniform_separators(string mac)
    {
        var match = TestSupport.AssertSingle(MacScanner, $"device {mac} joined", PiiType.MacAddress);
        Assert.Equal(mac, match.Value);
        Assert.Equal(PiiConfidence.High, match.Confidence);
    }

    [Theory]
    [InlineData("00:1A-2B:3C:4D:5E")]
    [InlineData("00:1A:2B:3C:4D")]
    [InlineData("00:1A:2B:3C:4D:5E:6F")]
    [InlineData("001A2B3C4D5E")]
    public void Rejects_malformed_macs(string invalid)
    {
        TestSupport.AssertNone(MacScanner, $"device {invalid} joined");
    }

    [Fact]
    public void Mac_pattern_does_not_fire_inside_a_full_ipv6_address()
    {
        TestSupport.AssertNone(MacScanner, "host 2001:0db8:85a3:0000:0000:8a2e:0370:7334 responded");
    }

    [Fact]
    public void A_mac_address_is_not_reported_as_ipv6()
    {
        TestSupport.AssertNone(IpScanner, "device 00:1a:2b:3c:4d:5e joined");
    }
}
