Run from repository root (.NET 10 SDK):
dotnet run --project tests/TE2_Qol/Sources -c Release -- src/TE2_Qol/TE2_Qol.modmenu.json tests/TE2_Qol/Sources/NativeStrings.json tests/TE2_Qol/Sources/RoyalDeskSources.json

Compiles actual source policy/catalog/classifier/text helpers against isolated game adapters. NativeStrings.json contains only the native entries used by this check, extracted from the locally installed localization asset. RoyalDeskSources.json captures 33 serialized desk definitions from the local shipped oil_rig bundle. The desk under the Multiplayer Only hierarchy is tested active and inactive; no prison/item exception is embedded in production code. These checks model spawn possibilities rather than simulate RNG or modify saves.
