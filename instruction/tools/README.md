# ツール

## playtest/（マップの確認）

生成したマップを `PuzzlePath` でたどり、設計の経路でクリアできるかを確認する。
マップを作った後に、決まりを守っているか・解けるかを調べるために使う。

- `Program.cs`: 確認本体。`MapCsv` で CSV を読み、`MapData.ValidatePath` と `PuzzlePath` で確認する
- `Stubs.cs`: Unity の型（`Mathf` など）の代用品。Unity なしで動かすため
- `bin/Release/net10.0/`: 前回のビルド結果（`playtest.exe`）。**今の instruction フォルダには無い**（作り直す必要がある。下の「注意」参照）

### 使い方

```
playtest.exe <MapData のフォルダ>
playtest.exe curve        （レベルごとの経路・障害物・自由マスの割合）
playtest.exe tutorial     （チュートリアルのギミックごとの成功数）
playtest.exe bonus        （10x10、全ギミックでの成功数）
playtest.exe obstruct     （障害物の割合ごとの平均）
```

引数なしの場合は `Program.cs` 内の既定パス（古いプロジェクトの場所）を使うので、
通常は MapData のフォルダを引数で指定する。

現在のフォルダ: `D:\test7\client\Assets\client\Resources\MapData`（`map_list.csv` と `maps\map_XXXXXX.csv`）

最後に `maps: N  pass: N  parse fail: 0  validate fail: 0  play fail: 0` が出れば OK。

### 注意

- このフォルダには csproj が無い。実行ファイルは以前のビルド（`bin/`）。作り直す時は、
  `MapCsv`・`MapData`・`PuzzlePath`・`MapGenerator` などのゲーム側ソース（`D:\test7\client\Assets\client\Scripts\...`）を
  コンパイルする csproj を用意する。ゲーム側の型が変わったら `Stubs.cs` と csproj も合わせる
- `Program.cs` 既定パスの `D:\test2\testshader2\client\Assets\mumu\Resources\MapData` は古い（今の MapData は `D:\test7\client\Assets\client\Resources\MapData`）。使う時は必ず引数で指定する
