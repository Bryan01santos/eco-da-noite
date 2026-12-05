using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;

// Script de EDITOR: empacota o projeto num .zip para subir ao GitHub
// (menu "Eco da Noite > 5. Exportar projeto") e captura a tela do jogo para o README
// (menu "Eco da Noite > 6. Capturar tela do jogo", com o Play ligado).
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
}
