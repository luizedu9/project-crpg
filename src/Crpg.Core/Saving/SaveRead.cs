namespace Crpg.Core.Saving;

/// <summary>A save read from a slot; <paramref name="FromBackup"/> when the slot's file was damaged and its backup was used.</summary>
public sealed record SaveRead(SaveFile Save, bool FromBackup);
