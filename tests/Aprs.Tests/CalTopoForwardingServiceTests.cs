using Aprs.Core;
using Aprs.Desktop.Configuration;
using Aprs.Desktop.Services;
using Aprs.Services;
using Xunit;

namespace Aprs.Tests;

public sealed class CalTopoForwardingServiceTests : IDisposable
{
    // Every service in this class runs on FakeCalTopo: a test must never send a position report to the
    // real caltopo.com (before 2026-12-12 they did, with a real call sign — standard P8).
    private readonly FakeCalTopo fake = new();

    private CalTopoForwardingService NewService(CalTopoSettings settings) => new(settings, fake);

    public void Dispose() => fake.Dispose();

    private sealed class FakeCalTopo : HttpMessageHandler
    {
        public readonly System.Collections.Concurrent.ConcurrentQueue<Uri> Requests = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Enqueue(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private static readonly DateTimeOffset TestTime =
        new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static CalTopoSettings EnabledSettings(int intervalSeconds = 60) => new(
        Enabled:                true,
        MapId:                  "TEST1",
        ForwardAprsIsPackets:   true,
        ForwardRfPackets:       true,
        MinimumIntervalSeconds: intervalSeconds);

    private static CalTopoSettings DisabledSettings() => new(
        Enabled:                false,
        MapId:                  "TEST1",
        ForwardAprsIsPackets:   true,
        ForwardRfPackets:       true,
        MinimumIntervalSeconds: 60);

    private static PositionAprsPacket MakePosition(
        string callsign = "KE4CON",
        int? ssid = null,
        double lat = 41.975,
        double lon = -88.455) =>
        new(
            RawLine:            $"{callsign}>APRS:!4118.50N/08827.30W>",
            SourceCallsign:     callsign,
            SourceSsid:         ssid,
            Destination:        "APRS",
            Path:               [],
            Information:        "!4118.50N/08827.30W>",
            ReceivedAtUtc:      TestTime,
            IsValid:            true,
            ValidationErrors:   [],
            QConstruct:         null,
            PositionType:       '!',
            Timestamp:          null,
            Latitude:           lat,
            Longitude:          lon,
            SymbolTableIdentifier: '/',
            SymbolCode:         '>',
            Comment:            string.Empty,
            CourseDegrees:      null,
            SpeedKnots:         null,
            AltitudeFeet:       null,
            PositionAmbiguity:  0);

    private static ParsedPacketEventArgs MakeArgs(AprsPacket packet,
        AprsPacketSource source = AprsPacketSource.AprsIs) =>
        new(packet, source);

    // ── Basic filtering ───────────────────────────────────────────────────

    [Fact]
    public void OnPacketParsed_WhenDisabled_DoesNotForward()
    {
        var svc = NewService(DisabledSettings());
        svc.OnPacketParsed(null, MakeArgs(MakePosition()));
        Assert.Equal(0, svc.ForwardedStationCount);
    }

    [Fact]
    public void OnPacketParsed_WhenMapIdEmpty_DoesNotForward()
    {
        var settings = EnabledSettings() with { MapId = "" };
        var svc = NewService(settings);
        svc.OnPacketParsed(null, MakeArgs(MakePosition()));
        Assert.Equal(0, svc.ForwardedStationCount);
    }

    [Fact]
    public void OnPacketParsed_ValidPosition_IncrementsForwardedCount()
    {
        var svc = NewService(EnabledSettings());
        svc.OnPacketParsed(null, MakeArgs(MakePosition()));
        Assert.Equal(1, svc.ForwardedStationCount);
    }

    [Fact]
    public void OnPacketParsed_NullPacket_DoesNotForward()
    {
        var svc = NewService(EnabledSettings());
        svc.OnPacketParsed(null, new ParsedPacketEventArgs(null, AprsPacketSource.AprsIs));
        Assert.Equal(0, svc.ForwardedStationCount);
    }

    [Fact]
    public void OnPacketParsed_InvalidPosition_DoesNotForward()
    {
        var svc = NewService(EnabledSettings());
        var pos = MakePosition() with { IsValid = false };
        svc.OnPacketParsed(null, MakeArgs(pos));
        Assert.Equal(0, svc.ForwardedStationCount);
    }

    [Fact]
    public void OnPacketParsed_PositionWithNullLatitude_DoesNotForward()
    {
        var svc = NewService(EnabledSettings());
        var pos = MakePosition() with { Latitude = null };
        svc.OnPacketParsed(null, MakeArgs(pos));
        Assert.Equal(0, svc.ForwardedStationCount);
    }

    [Fact]
    public void OnPacketParsed_NonPositionPacket_DoesNotForward()
    {
        var svc = NewService(EnabledSettings());
        var msg = new MessageAprsPacket(
            "N0CALL>APRS::KE4CON   :Hello{001",
            "N0CALL", null, "APRS", [], ":KE4CON   :Hello{001",
            TestTime, true, [],
            null, "KE4CON", "Hello{001", "Hello", "001",
            null, null, false, null, null, false, false, null);
        svc.OnPacketParsed(null, MakeArgs(msg));
        Assert.Equal(0, svc.ForwardedStationCount);
    }

    // ── Source filtering ──────────────────────────────────────────────────

    [Fact]
    public void OnPacketParsed_AprsIsPacket_WhenAprsIsDisabled_DoesNotForward()
    {
        var settings = EnabledSettings() with { ForwardAprsIsPackets = false };
        var svc = NewService(settings);
        svc.OnPacketParsed(null, MakeArgs(MakePosition(), AprsPacketSource.AprsIs));
        Assert.Equal(0, svc.ForwardedStationCount);
    }

    [Fact]
    public void OnPacketParsed_RfPacket_WhenRfDisabled_DoesNotForward()
    {
        var settings = EnabledSettings() with { ForwardRfPackets = false };
        var svc = NewService(settings);
        svc.OnPacketParsed(null, MakeArgs(MakePosition(), AprsPacketSource.TcpKiss));
        Assert.Equal(0, svc.ForwardedStationCount);
    }

    [Fact]
    public void OnPacketParsed_RfPacket_WhenRfEnabled_Forwards()
    {
        var svc = NewService(EnabledSettings());
        svc.OnPacketParsed(null, MakeArgs(MakePosition(), AprsPacketSource.TcpKiss));
        Assert.Equal(1, svc.ForwardedStationCount);
    }

    // ── Rate limiting ─────────────────────────────────────────────────────

    [Fact]
    public void OnPacketParsed_SameCallsignTwice_SecondIsRateLimited()
    {
        var svc = NewService(EnabledSettings(intervalSeconds: 60));
        var pos = MakePosition("KE4CON");
        svc.OnPacketParsed(null, MakeArgs(pos));
        svc.OnPacketParsed(null, MakeArgs(pos)); // should be rate-limited
        // Still only 1 station tracked (same callsign)
        Assert.Equal(1, svc.ForwardedStationCount);
    }

    [Fact]
    public void OnPacketParsed_DifferentCallsigns_BothForwarded()
    {
        var svc = NewService(EnabledSettings());
        svc.OnPacketParsed(null, MakeArgs(MakePosition("KE4CON")));
        svc.OnPacketParsed(null, MakeArgs(MakePosition("W9ABC")));
        Assert.Equal(2, svc.ForwardedStationCount);
    }

    [Fact]
    public void OnPacketParsed_SameCallsignDifferentSSID_BothForwarded()
    {
        var svc = NewService(EnabledSettings());
        svc.OnPacketParsed(null, MakeArgs(MakePosition("KE4CON", ssid: null)));
        svc.OnPacketParsed(null, MakeArgs(MakePosition("KE4CON", ssid: 9)));
        Assert.Equal(2, svc.ForwardedStationCount);
    }

    // ── Settings management ───────────────────────────────────────────────

    [Fact]
    public void ApplySettings_DisablesForwarding_AfterEnable()
    {
        var svc = NewService(EnabledSettings());
        svc.OnPacketParsed(null, MakeArgs(MakePosition("KE4CON")));
        Assert.Equal(1, svc.ForwardedStationCount);

        svc.ApplySettings(DisabledSettings());
        svc.OnPacketParsed(null, MakeArgs(MakePosition("W9ABC")));
        // W9ABC should not be forwarded now that settings are disabled
        Assert.Equal(1, svc.ForwardedStationCount);
    }

    [Fact]
    public void ResetRateLimits_ClearsForwardedCount()
    {
        var svc = NewService(EnabledSettings());
        svc.OnPacketParsed(null, MakeArgs(MakePosition("KE4CON")));
        Assert.Equal(1, svc.ForwardedStationCount);

        svc.ResetRateLimits();
        Assert.Equal(0, svc.ForwardedStationCount);
    }

    [Fact]
    public async Task OnPacketParsed_ValidPosition_PostsTheReportThroughTheGivenHandler()
    {
        var svc = NewService(EnabledSettings());
        svc.OnPacketParsed(null, MakeArgs(MakePosition("W9ABC", ssid: 7, lat: 41.5, lon: -88.25)));

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (fake.Requests.IsEmpty && DateTime.UtcNow < deadline)
            await Task.Delay(20);

        var uri = Assert.Single(fake.Requests);
        Assert.Equal("caltopo.com", uri.Host);
        Assert.Contains("id=W9ABC-7", uri.Query);
        Assert.Contains("lat=41.500000", uri.Query);
        Assert.Contains("lng=-88.250000", uri.Query);
        Assert.Contains("mapId=TEST1", uri.Query);
    }

    [Fact]
    public async Task OnPacketParsed_CommaDecimalCulture_StillSendsDotDecimals()
    {
        var before = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            var svc = NewService(EnabledSettings());
            svc.OnPacketParsed(null, MakeArgs(MakePosition("W9ABC", lat: 41.5, lon: -88.25)));

            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (fake.Requests.IsEmpty && DateTime.UtcNow < deadline)
                await Task.Delay(20);

            var uri = Assert.Single(fake.Requests);
            Assert.Contains("lat=41.500000", uri.Query);
            Assert.Contains("lng=-88.250000", uri.Query);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = before;
        }
    }

    // ── Default settings ──────────────────────────────────────────────────

    [Fact]
    public void DefaultSettings_AreDisabledWithEmptyMapId()
    {
        var d = CalTopoSettings.Default;
        Assert.False(d.Enabled);
        Assert.Equal(string.Empty, d.MapId);
        Assert.Equal(60, d.MinimumIntervalSeconds);
        Assert.True(d.ForwardAprsIsPackets);
        Assert.True(d.ForwardRfPackets);
    }
}
