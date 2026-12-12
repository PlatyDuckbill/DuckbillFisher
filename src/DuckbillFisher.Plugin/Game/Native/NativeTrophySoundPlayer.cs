using Dalamud.Plugin.Services;
using DuckbillFisher.Core;
using Lumina.Data.Files;
using Lumina.Data.Parsing.Scd;
using NativeSound = FFXIVClientStructs.FFXIV.Client.Sound.SoundManager;
using FFXIVClientStructs.FFXIV.Client.Sound;

namespace DuckbillFisher.Plugin;

internal enum TrophySoundState { Waiting, Ready, Played, Cooldown, AssetUnavailable, ContractMismatch, AddressUnavailable, PlaybackRejected, WrongThread }

/// <summary>Only game-owned, finite System-bus sounds. No pointer survives a call; the game releases playback.</summary>
internal sealed class NativeTrophySoundPlayer(IFramework framework, IDataManager data)
{
    private const string Asset = "sound/system/SE_UI.scd";
    // Installed KR/global SCD Sound descriptors, not the audio-table indices or guessed UI effect IDs.
    private static readonly uint[] Sounds = [63, 67, 79];
    private readonly bool[] ready = new bool[Sounds.Length];
    private bool prepared;
    private bool assetAvailable;

    public void Prepare()
    {
        if (prepared || !framework.IsInFrameworkUpdateThread) return;
        prepared = true;
        var file = data.GetFile<ScdFile>(Asset);
        if (file is null) return;
        assetAvailable = true;
        for (var i = 0; i < Sounds.Length; i++)
        {
            if (Sounds[i] >= file.SoundDataCount) continue;
            var sound = file.GetSound((int)Sounds[i]);
            ready[i] = sound.SoundBasicDesc.BusNumber == (byte)SoundBus.System &&
                sound.SoundBasicDesc.Type == SoundType.Normal &&
                !sound.SoundBasicDesc.Attribute.HasFlag(SoundAttribute.Loop) &&
                sound.SoundExtraDesc?.PlayTimeLength is >= 1000 and <= 2100;
        }
    }

    public unsafe TrophySoundState Play(TrophyCatchSound sound, bool legendary)
    {
        if (!framework.IsInFrameworkUpdateThread) return TrophySoundState.WrongThread;
        if (!Enum.IsDefined(sound)) return TrophySoundState.ContractMismatch;
        Prepare();
        if (!assetAvailable) return TrophySoundState.AssetUnavailable;
        if (!ready[(int)sound]) return TrophySoundState.ContractMismatch;
        var address = NativeSound.StaticAddressPointers.ppInstance;
        if (address == null || *address == null || NativeSound.MemberFunctionPointers.PlaySystemSound == null)
            return TrophySoundState.AddressUnavailable;
        var manager = *address;
        if (!float.IsFinite(manager->MasterVolume) || manager->MasterVolume is < 0 or > 1 ||
            !float.IsFinite(manager->ActiveVolume) || manager->ActiveVolume is < 0 or > 1)
            return TrophySoundState.ContractMismatch;
        if (manager->Disabled) return TrophySoundState.PlaybackRejected;
        // BypassVolumeRules bypasses player/party/other distance rules, not the System bus volume/mute.
        var result = manager->PlaySystemSound(Asset, legendary ? .9f : .75f, Sounds[(int)sound], 0, true,
            SoundVolumeCategory.BypassVolumeRules);
        return result != null ? TrophySoundState.Played : TrophySoundState.PlaybackRejected;
    }
}
