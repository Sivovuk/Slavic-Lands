# Sklonjeno za kasnije faze

Ovi fajlovi su napisani u prvoj verziji Faze 4, pre novog plana. Stoje van Unity projekta da se ne bi kompajlirali.
Kad dođe njihova faza, vrate se u `Slavic Lands/Assets/Scripts` i dodaju se veze opisane ispod.

- `Backlog_Kovceg/` - PlayerStorage, StorageChest, StorageUI

## Backlog - kovčeg

- PlayerController.EnsurePhase1Components: `EnsureComponent<Gameplay.Storage.PlayerStorage>();`, load iz `saveData.Storage`, save u `saveData.Storage` (čuvati podatke iz save-a dok PlayerStorage.IsLoaded nije true).
- PlayerProfileSaveData: `public List<ResourceSaveData> Storage = new();` (nova verzija šeme).
- StorageUI koristi `ResourceNames.Displayable` i `GetColor`, kojih više nema: prilagoditi ga na `InventoryUI` (Faza 9: boja po kategoriji, ikonica ili inicijali).
