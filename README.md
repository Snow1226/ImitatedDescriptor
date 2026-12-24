# ImitatedDescriptor
VMC Mod等で使用するためのVRC Avatar Descriptorの代替スクリプトです。


## セットアップ

1. アバターの Animator と同じ GameObject に **Imitated Descriptor** を追加します。
2. **FX** に Animator Controller を指定します。Base / Locomotion、Additive、Gesture、Action は設定保持のみです。
3. **Parameters** と **Menu** の New でアセットを作成します。Project の Create → Imitated Descriptor からも作成できます。
4. Parameters の Add Parameter で、FX の Animator パラメーターと同じ名前と型を登録します。
5. Menu の Add Control で操作を登録します。例えば帽子の表示を切り替える場合、FX に Bool の Hat と表示切替の遷移を作り、Parameters に Hat を登録します。Menu では Toggle、Parameter を Hat、Value を 1 に設定します。
6. メニューの表示と入力は外部 UI で実装します。CurrentMenu と ActivePuppet から現在の操作対象を取得できます。

## FX Mode

- **Overlay** は既存の Animator Controller がある場合、その出力に FX を重ねます。FX パラメーターの読み書きには ImitatedDescriptor の GetParameter / SetParameter を使います。
- **Replace Animator** は FX を Animator に直接割り当てます。無効化時には元の Controller に戻します。
- 元の Controller が空、または FX と同じ場合、どちらのモードでも Animator を直接使います。

ImitatedContact の Receiver はどちらのモードでも ImitatedDescriptor 経由で FX と Expression Parameters に出力します。Descriptor 欄が空の場合は自身または親階層から最も近い ImitatedDescriptor を使用します。無効または未設定の場合、通常の Animator への代替出力は行いません。

## Expressions

1 メニューにつき最大 8 項目です。Button は約 1 秒後に 0 に戻ります。Toggle は指定値と 0 を切り替えます。SubMenu と Puppet の Parameter は任意で、開いたときに指定値を設定し、戻るときに解除します。

| Puppet | Float パラメーターの順番 | 値 |
| --- | --- | --- |
| Radial | 1 個 | 0 ～ 1 |
| Two Axis | 水平、垂直 | -1 ～ 1 |
| Four Axis | 上、右、下、左 | 0 ～ 1 |

Saved の値は PlayerPrefs に保存します。別アバターと保存値を分ける場合は Save ID を指定してください。未指定時はオブジェクト名と Parameters アセット名を使います。Play モード中の Reset Expression Parameters で既定値に戻せます。Synced と補間時間は設定情報のみで、ネットワーク通信は行いません。

外部 UI からは Activate(index)、SetPuppet(Vector2)、Back()、CloseMenu() を呼び出せます。実行中にアセット参照を差し替えた場合は Initialize() で再初期化してください。
