using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Script de EDITOR: empacota o projeto num .zip para subir ao GitHub
// (menu "Eco da Noite > 5. Exportar projeto") e captura a tela do jogo para o README
// (menu "Eco da Noite > 6. Capturar tela do jogo", com o Play ligado). Também gera a versão para Windows
// que vai para o itch.io (menu "Eco da Noite > 7. Gerar versão para Windows").
//
// Entra só o que o Unity precisa para abrir o projeto em outro computador:
//   Assets/          (scripts, arte, sons, cenas, dados da história, com os arquivos .meta)
//   Packages/        (manifest.json e packages-lock.json: a lista de pacotes)
//   ProjectSettings/ (configurações do projeto)
//   Screenshots/     (capturas da tela com F12, usadas no README)
// Ficam de fora as pastas que o Unity recria sozinho (Library, Temp, Logs, obj, UserSettings, Build).
public static class ExportarProjeto
{
    static readonly string[] Pastas = { "Assets", "Packages", "ProjectSettings", "Screenshots" };

    // Captura a tela do jogo (sem a interface do Unity) em <pasta do projeto>/Screenshots.
    // Use com o Play ligado; a resolução é a escolhida na aba Game (ex.: Full HD 1920x1080).
    [MenuItem("Eco da Noite/6. Capturar tela do jogo (no Play)", priority = 21)]
    public static void CapturarTela()
    {
        string pasta = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Screenshots");
        Directory.CreateDirectory(pasta);
        string arquivo = Path.Combine(pasta, "eco_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
        ScreenCapture.CaptureScreenshot(arquivo);
        Debug.Log("[Capturar tela] " + arquivo);
    }

    [MenuItem("Eco da Noite/6. Capturar tela do jogo (no Play)", true)]
    static bool PodeCapturar() => EditorApplication.isPlaying;

    [MenuItem("Eco da Noite/5. Exportar projeto (zip para o GitHub)", priority = 20)]
    public static void Exportar()
    {
        AssetDatabase.SaveAssets();
        string raiz = Directory.GetParent(Application.dataPath).FullName;
        string destino = Path.Combine(raiz, "EcoDaNoite_projeto.zip");
        if (File.Exists(destino)) File.Delete(destino);

        int arquivos = 0;
        using (FileStream saida = new FileStream(destino, FileMode.Create))
        using (ZipArchive zip = new ZipArchive(saida, ZipArchiveMode.Create))
        {
            foreach (string pasta in Pastas)
            {
                string caminho = Path.Combine(raiz, pasta);
                if (!Directory.Exists(caminho)) continue;
                foreach (string arquivo in Directory.GetFiles(caminho, "*", SearchOption.AllDirectories))
                {
                    string relativo = arquivo.Substring(raiz.Length + 1).Replace('\\', '/');
                    EditorUtility.DisplayProgressBar("Exportando o projeto", relativo, 0.5f);
                    ZipArchiveEntry entrada = zip.CreateEntry(relativo, System.IO.Compression.CompressionLevel.Optimal);
                    entrada.LastWriteTime = File.GetLastWriteTime(arquivo);
                    using (Stream dentro = entrada.Open())
                    using (FileStream fora = new FileStream(arquivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        fora.CopyTo(dentro);
                    arquivos++;
                }
            }
        }
        EditorUtility.ClearProgressBar();

        long tamanho = new FileInfo(destino).Length;
        Debug.Log("[Exportar projeto] " + arquivos + " arquivos em " + destino + " (" + (tamanho / 1048576f).ToString("0.0") + " MB)");
        EditorUtility.DisplayDialog("Projeto exportado",
            arquivos + " arquivos em\n" + destino + "\n(" + (tamanho / 1048576f).ToString("0.0") + " MB)", "OK");
    }

    // ====================================================================
    // VERSÃO PARA WINDOWS (o jogo pronto, sem precisar do Unity)
    // ====================================================================
    // Gera Builds/EcoDaNoite_Windows (EcoDaNoite.exe + pastas) e, na pasta do projeto, o
    // EcoDaNoite_Windows.zip: é este zip que se envia ao itch.io (projeto "Downloadable", marcado como Windows).
    // As cenas e a ordem delas vêm do "Build Settings", que o "1. Montar o jogo" preenche.
    [MenuItem("Eco da Noite/7. Gerar versão para Windows (zip para o itch.io)", priority = 22)]
    public static void GerarVersaoWindows()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Versão para Windows", "Pare o Play antes de gerar a versão.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var cenas = new List<string>();
        foreach (EditorBuildSettingsScene cena in EditorBuildSettings.scenes)
            if (cena.enabled && File.Exists(cena.path)) cenas.Add(cena.path);
        if (cenas.Count == 0)
        {
            EditorUtility.DisplayDialog("Versão para Windows", "Não há cenas no Build Settings. Rode antes \"Eco da Noite > 1. Montar o jogo\".", "OK");
            return;
        }

        string raiz = Directory.GetParent(Application.dataPath).FullName;
        string pasta = Path.Combine(raiz, "Builds", "EcoDaNoite_Windows");
        if (Directory.Exists(pasta)) Directory.Delete(pasta, true); // começa do zero: nada de arquivo velho no zip

        var opcoes = new BuildPlayerOptions
        {
            scenes = cenas.ToArray(),
            locationPathName = Path.Combine(pasta, "EcoDaNoite.exe"),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };
        BuildReport relatorio = BuildPipeline.BuildPlayer(opcoes);
        if (relatorio.summary.result != BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Versão para Windows", "A versão não foi gerada (" + relatorio.summary.result + ", " +
                                        relatorio.summary.totalErrors + " erro(s)). Veja o Console.", "OK");
            return;
        }

        // Pastas que o Unity cria só para depuração: não vão para quem joga
        foreach (string extra in Directory.GetDirectories(pasta))
            if (extra.EndsWith("_DoNotShip") || extra.Contains("_BackUpThisFolder_ButDontShipItWithYourGame"))
                Directory.Delete(extra, true);

        string destino = Path.Combine(raiz, "EcoDaNoite_Windows.zip");
        int arquivos = Compactar(pasta, destino, "Gerando o zip para o itch.io");
        long tamanho = new FileInfo(destino).Length;
        Debug.Log("[Versão para Windows] " + arquivos + " arquivos em " + destino + " (" + (tamanho / 1048576f).ToString("0.0") + " MB)");
        EditorUtility.DisplayDialog("Versão para Windows pronta",
            "Jogo: " + Path.Combine(pasta, "EcoDaNoite.exe") + "\n\nZip para o itch.io (" + (tamanho / 1048576f).ToString("0.0") + " MB):\n" + destino, "OK");
        EditorUtility.RevealInFinder(destino);
    }

    // Abre o EcoDaNoite.exe gerado pelo item 7, para testar o jogo do jeito que quem baixar do itch.io vai jogar
    // (sem o Unity: tela cheia, menu principal e sem os atalhos de teste F3 a F11).
    [MenuItem("Eco da Noite/8. Jogar a versão para Windows", priority = 23)]
    public static void JogarVersaoWindows()
    {
        string exe = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "EcoDaNoite_Windows", "EcoDaNoite.exe");
        if (!File.Exists(exe))
        {
            EditorUtility.DisplayDialog("Versão para Windows", "Ainda não há versão gerada. Use antes \"Eco da Noite > 7. Gerar versão para Windows\".", "OK");
            return;
        }
        var abrir = new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) };
        System.Diagnostics.Process.Start(abrir);
    }

    // Põe todos os arquivos de uma pasta (com as subpastas) num .zip; os caminhos ficam relativos à pasta
    static int Compactar(string pasta, string destino, string titulo)
    {
        if (File.Exists(destino)) File.Delete(destino);
        int arquivos = 0;
        try
        {
            using (FileStream saida = new FileStream(destino, FileMode.Create))
            using (ZipArchive zip = new ZipArchive(saida, ZipArchiveMode.Create))
            {
                foreach (string arquivo in Directory.GetFiles(pasta, "*", SearchOption.AllDirectories))
                {
                    string relativo = arquivo.Substring(pasta.Length + 1).Replace('\\', '/');
                    EditorUtility.DisplayProgressBar(titulo, relativo, 0.5f);
                    ZipArchiveEntry entrada = zip.CreateEntry(relativo, System.IO.Compression.CompressionLevel.Optimal);
                    entrada.LastWriteTime = File.GetLastWriteTime(arquivo);
                    using (Stream dentro = entrada.Open())
                    using (FileStream fora = new FileStream(arquivo, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        fora.CopyTo(dentro);
                    arquivos++;
                }
            }
        }
        finally { EditorUtility.ClearProgressBar(); }
        return arquivos;
    }
}
