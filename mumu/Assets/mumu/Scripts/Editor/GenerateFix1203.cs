using System.IO;
using System.Diagnostics;
using Debug = UnityEngine.Debug;
using UnityEditor;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// 冒険マップの作り直し（20×30 制限・テスト用の最初の10ステージ）。メニューから実行する
    /// </summary>
    public static class GenerateFix1203
    {
        /// <summary>作るステージ数（テスト用の最初の10ステージ）</summary>
        private const int StageCount = 10;
        /// <summary>実行するスクリプト（instruction/tools/scripts）。プロジェクトの外にある</summary>
        private const string ScriptRelativePath = "../../instruction/tools/scripts/generatefix1203.ps1";

        /// <summary>
        /// マップを作り直す（mumu/generatefix1203 から実行）
        /// </summary>
        [MenuItem("mumu/generatefix1203")]
        public static void Build()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string scriptPath = Path.GetFullPath(Path.Combine(Application.dataPath, ScriptRelativePath));
            if (!File.Exists(scriptPath))
            {
                Debug.LogError($"[GenerateFix1203] スクリプトが見つかりません: {scriptPath}");
                return;
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\" -Stages {StageCount} -Client \"{projectRoot}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            Debug.Log($"[GenerateFix1203] {StageCount} ステージを作り直します（数十秒かかります）");
            using (var process = new Process { StartInfo = startInfo })
            {
                process.OutputDataReceived += (_sender, _e) => { if (_e.Data != null) Debug.Log(_e.Data); };
                process.ErrorDataReceived += (_sender, _e) => { if (_e.Data != null) Debug.LogError(_e.Data); };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();

                if (process.ExitCode != 0)
                {
                    Debug.LogError($"[GenerateFix1203] 失敗しました（終了コード {process.ExitCode}）。上のログを確認してください");
                    return;
                }
            }

            AssetDatabase.Refresh();
            Debug.Log("[GenerateFix1203] 完了。MapData を読み直しました");
        }
    }
}
