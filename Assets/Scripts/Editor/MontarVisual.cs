using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Parte VISUAL do montador (continua MontarJogo.cs):
//   - camada "Chao" (fica embaixo de tudo) para o chão e as sombras no chão
//   - pós-processamento: brilho das luzes (bloom), vinheta, cor fria, granulado de filme
//   - sombras projetadas: árvores, pedras, construções e pessoas fazem sombra na luz da lanterna,
//     dos postes e da fogueira (componente Shadow Caster 2D)
//   - sombra oval embaixo de cada coisa, para nada parecer flutuando
//   - partículas: fumaça da chaminé, faíscas da fogueira, neblina baixa, neve caindo e respiração da Lena
//   - relevo (normal maps) nos objetos, personagens e chão: a luz ilumina o lado certo de cada coisa
//   - sombra da lua: cada objeto e personagem projeta uma sombra comprida no chão
//   - feixe volumétrico: a luz da lanterna aparece no ar, cortada pelas sombras
public static partial class MontarJogo
{
    const string CamadaChao = "Chao";
    const string PastaVisual = PastaDados + "/Visual";

    static int idCamadaChao;
    static Material materialParticula;
    static Sprite spriteSombra;

    static void PrepararVisual()
    {
        idCamadaChao = GarantirCamadaChao();
        Pasta(PastaVisual);
        spriteSombra = Imagem("Efeitos/sombra_oval");

        // Relevo (normal maps) dos objetos e personagens: só refaz o que mudou
        GerarNormais.Atualizar(PastaArte + "/Props", 7f, 4f);
        GerarNormais.Atualizar(PastaArte + "/Characters", 5f, 3f);
        GerarNormais.Atualizar(PastaArte + "/Interiores/Moveis", 8f, 3f); // móveis em 128 px por metro

        // Partículas usam o mesmo material das sprites (recebem as luzes 2D), com uma textura suave
        string caminho = PastaVisual + "/Particula.mat";
        materialParticula = AssetDatabase.LoadAssetAtPath<Material>(caminho);
        if (materialParticula == null && materialSprite != null)
        {
            materialParticula = new Material(materialSprite);
            AssetDatabase.CreateAsset(materialParticula, caminho);
        }
        if (materialParticula != null)
        {
            materialParticula.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(PastaArte + "/Efeitos/particula.png"));
            EditorUtility.SetDirty(materialParticula);
        }
    }

    // Cria a camada de desenho "Chao" (embaixo da Default), se ainda não existir.
    static int GarantirCamadaChao()
    {
        foreach (SortingLayer camada in SortingLayer.layers)
            if (camada.name == CamadaChao) return camada.id;

        var gerenciador = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty lista = gerenciador.FindProperty("m_SortingLayers");
        lista.InsertArrayElementAtIndex(0); // posição 0 = desenhada primeiro (embaixo de tudo)
        SerializedProperty nova = lista.GetArrayElementAtIndex(0);
        nova.FindPropertyRelative("name").stringValue = CamadaChao;
        nova.FindPropertyRelative("uniqueID").uintValue = (uint)Random.Range(100000, int.MaxValue);
        nova.FindPropertyRelative("locked").boolValue = false;
        gerenciador.ApplyModifiedPropertiesWithoutUndo();

        foreach (SortingLayer camada in SortingLayer.layers)
            if (camada.name == CamadaChao) return camada.id;
        Debug.LogWarning("Eco da Noite: não consegui criar a camada 'Chao'. O chão vai usar a camada Default.");
        return 0;
    }

    static int[] TodasAsCamadas()
    {
        var ids = new List<int>();
        foreach (SortingLayer camada in SortingLayer.layers) ids.Add(camada.id);
        return ids.ToArray();
    }

    // ---------- Pós-processamento ----------

    static void PosProcessamento(Camera cam)
    {
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        string caminho = PastaVisual + "/PosProcessamento.asset";
        AssetDatabase.DeleteAsset(caminho);
        var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(perfil, caminho);

        var bloom = Efeito<Bloom>(perfil);          // as luzes "brilham" e vazam um pouco
        bloom.threshold.value = 0.95f;
        bloom.intensity.value = 0.9f;
        bloom.scatter.value = 0.65f;
        bloom.tint.value = new Color(1f, 0.92f, 0.8f);

        var vinheta = Efeito<Vignette>(perfil);     // bordas escuras
        vinheta.intensity.value = 0.38f;
        vinheta.smoothness.value = 0.45f;
        vinheta.color.value = Hex("#05080F");

        var cor = Efeito<ColorAdjustments>(perfil); // frio e com mais contraste
        cor.postExposure.value = 0.25f;
        cor.contrast.value = 12f;
        cor.saturation.value = -12f;
        cor.colorFilter.value = new Color(0.93f, 0.96f, 1f);

        var grao = Efeito<FilmGrain>(perfil);       // granulado de filme
        grao.type.value = FilmGrainLookup.Medium1;
        grao.intensity.value = 0.22f;
        grao.response.value = 0.8f;

        var aberracao = Efeito<ChromaticAberration>(perfil); // leve distorção de cor nas bordas
        aberracao.intensity.value = 0.08f;

        var tons = Efeito<SplitToning>(perfil);      // sombras azuladas, luzes quentes (visual de cinema)
        tons.shadows.value = new Color(0.40f, 0.49f, 0.63f);
        tons.highlights.value = new Color(0.64f, 0.53f, 0.41f);
        tons.balance.value = -18f;

        var tonemap = Efeito<Tonemapping>(perfil);   // luzes fortes "rolam" para o branco em vez de estourar
        tonemap.mode.value = TonemappingMode.Neutral;

        var balanco = Efeito<WhiteBalance>(perfil);  // noite fria
        balanco.temperature.value = -10f;

        EditorUtility.SetDirty(perfil);
        AssetDatabase.SaveAssets();

        var volume = new GameObject("PosProcessamento").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.sharedProfile = perfil;
    }

    static T Efeito<T>(VolumeProfile perfil) where T : VolumeComponent
    {
        T efeito = perfil.Add<T>(true);
        efeito.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(efeito, perfil);
        return efeito;
    }

    // ---------- Sombras ----------

    // Sombra oval escura no chão, embaixo do objeto (largura e altura em metros)
    static SpriteRenderer SombraNoChao(GameObject alvo, float largura, float altura)
    {
        var obj = new GameObject("SombraNoChao");
        obj.transform.SetParent(alvo.transform, false);
        obj.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        obj.transform.localScale = new Vector3(largura, altura * 2f, 1f); // a imagem tem 1 x 0,5 m
        var render = obj.AddComponent<SpriteRenderer>();
        render.sprite = spriteSombra;
        if (materialSprite != null) render.sharedMaterial = materialSprite;
        render.color = new Color(0.02f, 0.03f, 0.06f, 0.55f);
        render.sortingLayerID = idCamadaChao;
        render.sortingOrder = 10;
        return render;
    }

    // Sombra projetada pelas luzes. A forma é a "base" do objeto (tronco, parede, pés),
    // e a sombra só escurece o chão: árvores e casas continuam iluminadas por cima.
    static void SombraProjetada(GameObject alvo, Vector2 tamanho, Vector2 deslocamento, bool circulo)
    {
        var obj = new GameObject("SombraProjetada");
        obj.transform.SetParent(alvo.transform, false);
        Collider2D forma;
        if (circulo)
        {
            var c = obj.AddComponent<CircleCollider2D>();
            c.radius = tamanho.x;
            c.offset = deslocamento;
            forma = c;
        }
        else
        {
            var b = obj.AddComponent<BoxCollider2D>();
            b.size = tamanho;
            b.offset = deslocamento;
            forma = b;
        }
        forma.isTrigger = true; // só dá a forma da sombra: não bloqueia ninguém

        var caster = obj.AddComponent<ShadowCaster2D>(); // usa o collider acima como forma
        caster.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
        var so = new SerializedObject(caster);
        SerializedProperty camadas = so.FindProperty("m_ApplyToSortingLayers");
        if (camadas != null && idCamadaChao != 0)
        {
            camadas.arraySize = 1;
            camadas.GetArrayElementAtIndex(0).intValue = idCamadaChao;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void SombraDaLuz(Light2D luz, float intensidade)
    {
        luz.shadowsEnabled = intensidade > 0f;
        luz.shadowIntensity = intensidade;
        luz.shadowSoftness = 0.35f;
    }

    // ---------- Relevo e volume das luzes ----------

    // Liga o relevo (normal maps) na luz. "altura": quão acima do chão a luz está (metros).
    // Mais baixa = luz mais rasante = relevo mais marcado.
    static void RelevoDaLuz(Light2D luz, float altura)
    {
        var so = new SerializedObject(luz);
        so.FindProperty("m_NormalMapQuality").intValue = (int)Light2D.NormalMapQuality.Accurate;
        so.FindProperty("m_NormalMapDistance").floatValue = altura;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Faz a luz aparecer "no ar" (como em neblina). Com sombras, os troncos cortam o feixe.
    static void VolumeDaLuz(Light2D luz, float intensidade, bool comSombras)
    {
        luz.volumetricEnabled = true;
        luz.volumeIntensity = intensidade;
        luz.volumetricShadowsEnabled = comSombras;
        luz.shadowVolumeIntensity = 0.85f;
    }

    // ---------- Sombra da lua ----------

    // Uma cópia escura da própria imagem, deitada no chão: a lua fica no alto, à esquerda.
    // A sombra é "cisalhada": a base continua presa no pé do objeto e o topo estica para baixo e à direita
    //   x' = x + k·y      y' = -comprimento·y
    // O Unity não tem cisalhamento direto, então a matriz vira rotação · escala · rotação (pai e filho).
    static SpriteRenderer SombraDaLua(GameObject alvo, float comprimento)
    {
        var origem = alvo.GetComponent<SpriteRenderer>();
        if (origem == null || origem.sprite == null) return null;

        float k = comprimento * Mathf.Tan(32f * Mathf.Deg2Rad);
        float a = 1f, b = k, c = 0f, d = -comprimento;
        float e = (a + d) / 2f, f = (a - d) / 2f, g = (c + b) / 2f, h = (c - b) / 2f;
        float q = Mathf.Sqrt(e * e + h * h), r = Mathf.Sqrt(f * f + g * g);
        float a1 = Mathf.Atan2(g, f), a2 = Mathf.Atan2(h, e);
        float giroFilho = (a2 - a1) / 2f, giroPai = (a2 + a1) / 2f;

        var pai = new GameObject("SombraDaLua");
        pai.transform.SetParent(alvo.transform, false);
        pai.transform.localRotation = Quaternion.Euler(0f, 0f, giroPai * Mathf.Rad2Deg);
        pai.transform.localScale = new Vector3(q + r, q - r, 1f);

        var obj = new GameObject("Forma");
        obj.transform.SetParent(pai.transform, false);
        obj.transform.localRotation = Quaternion.Euler(0f, 0f, giroFilho * Mathf.Rad2Deg);

        var render = obj.AddComponent<SpriteRenderer>();
        render.sprite = origem.sprite;
        render.flipX = origem.flipX;
        if (materialSprite != null) render.sharedMaterial = materialSprite;
        render.color = new Color(0.01f, 0.02f, 0.05f, 0.34f);
        render.sortingLayerID = idCamadaChao;
        render.sortingOrder = 5;
        return render;
    }

    // ---------- Pegadas ----------

    static void DeixarPegadas(GameObject quem, string imagem, float passo, float afastamento, Color cor, float duracao)
    {
        var pegadas = quem.AddComponent<Pegadas>();
        pegadas.pegada = Imagem("Efeitos/" + imagem);
        pegadas.material = materialSprite;
        pegadas.camadaChao = idCamadaChao;
        pegadas.passo = passo;
        pegadas.afastamento = afastamento;
        pegadas.cor = cor;
        pegadas.duracao = duracao;
        pegadas.corpo = quem.GetComponent<SpriteRenderer>();
    }

    // ---------- Partículas ----------

    static ParticleSystem NovasParticulas(string nome, Transform pai, Vector2 posicao, int ordem)
    {
        var obj = new GameObject(nome);
        obj.transform.SetParent(pai, false);
        obj.transform.position = posicao;
        var ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 0f;
        main.gravityModifier = 0f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Circle;
        forma.radius = 0.1f;

        var render = obj.GetComponent<ParticleSystemRenderer>();
        render.renderMode = ParticleSystemRenderMode.Billboard;
        if (materialParticula != null) render.sharedMaterial = materialParticula;
        render.sortingOrder = ordem;
        return ps;
    }

    static void Velocidade(ParticleSystem ps, Vector2 minimo, Vector2 maximo)
    {
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(minimo.x, maximo.x);
        vel.y = new ParticleSystem.MinMaxCurve(minimo.y, maximo.y);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
    }

    // Aparece aos poucos, fica e some aos poucos (frações da vida da partícula)
    static void Desvanecer(ParticleSystem ps, float aparece, float comecaASumir)
    {
        var cor = ps.colorOverLifetime;
        cor.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, aparece),
                          new GradientAlphaKey(1f, comecaASumir), new GradientAlphaKey(0f, 1f) });
        cor.color = new ParticleSystem.MinMaxGradient(g);
    }

    static void Crescer(ParticleSystem ps, float inicio, float fim)
    {
        var tam = ps.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, inicio, 1f, fim));
    }

    static void Balanco(ParticleSystem ps, float forca, float frequencia)
    {
        var ruido = ps.noise;
        ruido.enabled = true;
        ruido.strength = forca;
        ruido.frequency = frequencia;
    }

    static void FumacaDaChamine(Transform pai, Vector2 posicao)
    {
        var ps = NovasParticulas("FumacaDaChamine", pai, posicao, 4000);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startColor = new Color(0.62f, 0.66f, 0.74f, 0.35f);
        main.maxParticles = 60;
        var emissao = ps.emission;
        emissao.rateOverTime = 5f;
        Velocidade(ps, new Vector2(0.15f, 0.45f), new Vector2(0.45f, 0.75f)); // sobe e o vento leva para a direita
        Crescer(ps, 0.6f, 2.2f);
        Desvanecer(ps, 0.15f, 0.5f);
        Balanco(ps, 0.15f, 0.5f);
    }

    static void FaiscasDaFogueira(Transform pai, Vector2 posicao)
    {
        var ps = NovasParticulas("Faiscas", pai, posicao, 4001);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), new Color(1f, 0.45f, 0.15f));
        main.maxParticles = 40;
        var forma = ps.shape;
        forma.radius = 0.25f;
        var emissao = ps.emission;
        emissao.rateOverTime = 14f;
        Velocidade(ps, new Vector2(-0.25f, 0.6f), new Vector2(0.25f, 1.5f));
        Crescer(ps, 1f, 0.3f);
        Desvanecer(ps, 0.05f, 0.6f);
        Balanco(ps, 0.35f, 1.2f);
    }

    static void Neblina(Transform pai, float largura, float altura) => Neblina(pai, largura, altura, Vector2.zero, 1f);

    // origem: canto de baixo/esquerda da área; densidade: 1 = a do exterior (a trilha usa mais)
    static void Neblina(Transform pai, float largura, float altura, Vector2 origem, float densidade)
    {
        var ps = NovasParticulas("Neblina", pai, origem + new Vector2(largura / 2f, altura / 2f), 4500);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(16f, 24f);
        main.startSize = new ParticleSystem.MinMaxCurve(4f, 8f);
        main.startColor = new Color(0.80f, 0.86f, 0.96f, Mathf.Min(0.2f, 0.12f * densidade));
        main.maxParticles = Mathf.RoundToInt(260 * densidade);
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(largura, altura, 0.1f);
        var emissao = ps.emission;
        emissao.rateOverTime = 9f * densidade;
        Velocidade(ps, new Vector2(0.12f, -0.05f), new Vector2(0.30f, 0.05f)); // arrasta devagar com o vento
        Desvanecer(ps, 0.3f, 0.7f);
    }

    // Neve caindo NO MAPA (não na tela): os flocos brilham quando passam pela lanterna e pelos postes
    static void NeveNoMundo(Camera cam)
    {
        var ps = NovasParticulas("NeveCaindo", cam.transform, (Vector2)cam.transform.position + new Vector2(0f, 1f), 4600);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.08f);
        main.startColor = new Color(1f, 1f, 1f, 0.9f);
        main.maxParticles = 1400;
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(26f, 16f, 0.1f);
        var emissao = ps.emission;
        emissao.rateOverTime = 150f;
        Velocidade(ps, new Vector2(0.15f, -1.3f), new Vector2(0.6f, -0.7f));
        Desvanecer(ps, 0.1f, 0.8f);
        Balanco(ps, 0.3f, 0.6f);
    }

    // Vapor da respiração no frio: uma baforada a cada 3 segundos
    static void Respiracao(Transform quem)
    {
        var ps = NovasParticulas("Respiracao", quem, (Vector2)quem.position + new Vector2(0f, 1.25f), 4002);
        var main = ps.main;
        main.duration = 3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
        main.startColor = new Color(0.92f, 0.95f, 1f, 0.4f);
        main.maxParticles = 30;
        var forma = ps.shape;
        forma.radius = 0.03f;
        var emissao = ps.emission;
        emissao.rateOverTime = 0f;
        emissao.SetBursts(new[] { new ParticleSystem.Burst(0.2f, (short)5) });
        Velocidade(ps, new Vector2(-0.15f, 0.15f), new Vector2(0.15f, 0.35f));
        Crescer(ps, 1f, 3.5f);
        Desvanecer(ps, 0.1f, 0.3f);
        Balanco(ps, 0.1f, 0.8f);
    }
}
