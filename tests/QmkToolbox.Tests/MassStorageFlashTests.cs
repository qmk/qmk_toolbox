using NSubstitute;
using QmkToolbox.Core.Bootloader;
using QmkToolbox.Core.Models;
using QmkToolbox.Core.Services;
using QmkToolbox.Usb.Discovery;
using Xunit;

namespace QmkToolbox.Tests;

/// <summary>
/// Flashes a UF2 board through the orchestrator, with a temp directory carrying the marker
/// file standing in for the board's mounted volume.
/// </summary>
public sealed class MassStorageFlashTests : IDisposable
{
    /// <summary>Reports one volume, running a hook each time the volumes are scanned.</summary>
    private sealed class ScanHookResolver(string volume) : IUsbDeviceResolver
    {
        public Action? OnScan { get; set; }

        public IEnumerable<string> EnumerateSerialPorts(UsbDeviceInfo device) => [];

        public IEnumerable<string> EnumerateVolumes(UsbDeviceInfo device)
        {
            OnScan?.Invoke();
            return [volume];
        }
    }

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ms-flash-test-{Guid.NewGuid():N}");
    private readonly string _volume;
    private readonly string _firmware;
    private readonly List<string> _errors = [];
    private readonly ScanHookResolver _resolver;
    private readonly FlashOrchestrator _orchestrator;
    private readonly UsbDeviceInfo _board = new(0x239A, 0x00FF, 0, "Test", "Board", "path0", isMassStorage: true);

    public MassStorageFlashTests()
    {
        _volume = Path.Combine(_root, "volume");
        Directory.CreateDirectory(_volume);
        File.WriteAllText(Path.Combine(_volume, "INFO_UF2.TXT"), "UF2 Bootloader v3.0\n");
        _firmware = Path.Combine(_root, "firmware.uf2");
        File.WriteAllText(_firmware, "new firmware");

        _resolver = new ScanHookResolver(_volume);
        _orchestrator = new FlashOrchestrator(new BootloaderServices(
            Substitute.For<IFlashToolProvider>(), _resolver, (msg, type) =>
            {
                if (type == MessageType.Error)
                {
                    lock (_errors)
                        _errors.Add(msg);
                }
            })
        {
            VolumeProbeDelayMs = 1,
            ProcessRunner = new CapturingProcessRunner(),
        });
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task Flash_CopiesTheFirmwareOntoTheVolumeAsync()
    {
        Assert.True(await _orchestrator.OnDeviceConnectedAsync(_board, false));

        await _orchestrator.FlashAllAsync("atmega32u4", _firmware);

        Assert.Equal("new firmware", await File.ReadAllTextAsync(Path.Combine(_volume, "NEW.UF2")));
    }

    [Fact]
    public async Task Flash_WhenTheTargetNameIsALink_LeavesTheLinkedFileAloneAsync()
    {
        string linked = Path.Combine(_root, "elsewhere.txt");
        await File.WriteAllTextAsync(linked, "untouched");
        File.CreateSymbolicLink(Path.Combine(_volume, "NEW.UF2"), linked);
        Assert.True(await _orchestrator.OnDeviceConnectedAsync(_board, false));

        await _orchestrator.FlashAllAsync("atmega32u4", _firmware);

        Assert.Equal("untouched", await File.ReadAllTextAsync(linked));
        Assert.Contains(_errors, e => e.Contains("is a link"));
    }

    [Fact]
    public async Task Connect_WhenTheBoardIsRemovedDuringTheVolumeScan_RegistersNothingAsync()
    {
        _resolver.OnScan = () => _orchestrator.OnDeviceDisconnected(_board, false);

        Assert.False(await _orchestrator.OnDeviceConnectedAsync(_board, false));

        Assert.False(_orchestrator.HasBootloaders);
    }
}
