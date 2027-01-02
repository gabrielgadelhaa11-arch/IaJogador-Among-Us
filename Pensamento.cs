using TMPro;
using UnityEngine;

namespace IaJogadora;

// Bolhinha com a imaginacao dela (so aparece pra voce)
static class Pensamento
{
    static TextMeshPro bolha;
    static float proxima, some;

    static readonly string[] Geral =
    {
        "sera que pato vota?", "e se eu for uma geladeira", "queria um pastel",
        "sou o protagonista", "esqueci o que eu ia fazer", "imagina um gato de capacete",
        "esse botao parece gostoso", "sera que o chao e lava?", "plano perfeito... qual era?"
    };

    static readonly string[] NomesCores = { "vermelho", "azul", "verde", "rosa", "laranja", "amarelo", "preto",
        "branco", "roxo", "marrom", "ciano", "lima", "vinho", "rose", "banana", "cinza", "bege", "coral" };

    static string NomeCor(int cor) => cor >= 0 && cor < NomesCores.Length ? NomesCores[cor] : "estranho";

    static readonly string[] Dutos = { "dutos... dutos...", "o duto e minha casa", "so mais um dutinho", "o duto me chamou" };
    static bool noDuto;

    static bool QuerDuto() => Cerebro.Vontade == "indo dutar" || Cerebro.Vontade == "cheirando um duto";

    static string Frase()
    {
        if (QuerDuto()) return Dutos[Random.Range(0, Dutos.Length)];

        string rival = Cerebro.Rival == 255 ? "alguem" : Cerebro.Nome(Cerebro.Rival);
        // Fobia tem falas proprias, em maiusculo
        var f = Cerebro.Fobia;
        if (f == "banana") return Lobby.FalasBanana[Random.Range(0, Lobby.FalasBanana.Length)];
        if (f != null && Random.value < 0.5f)
        {
            string c = f.ToUpperInvariant();
            string[] falas = { c + ".", c + " NAO. " + c + " NAO", "SUMAM COM O " + c, "ODEIO " + c };
            return falas[Random.Range(0, falas.Length)];
        }

        // Ameacas personalizadas quando a rixa ta viva
        var info = Cerebro.Rival == 255 ? null : GameData.Instance.GetPlayerById(Cerebro.Rival);
        if (info != null && !info.IsDead && (Cerebro.Fobia != null || Random.value < 0.5f))
            return Random.value < 0.5f
                ? "Chegou sua hora " + info.PlayerName
                : "Vou te matar " + NomeCor(info.DefaultOutfit.ColorId);

        string[] lista = Cerebro.Humor().Split(" (")[0] switch
        {
            "COM RAIVA" => new[] { rival + " me paga", "grrrr", "vou virar a mesa" },
            "com medo" => new[] { "ouvi um barulho", "mamae...", "nao olha pra tras" },
            "paranoica" => new[] { rival + " ta me seguindo?", "todo mundo e sus", "ate a parede e sus" },
            "feliz" => new[] { "la la la", "amo essa nave", "dia lindo no espaco" },
            "carente" => new[] { "alguem brinca comigo", "me notem", "quero um abraco" },
            "vingativa" => new[] { "anotei seu nome, " + rival, "a vinganca vem", "hehe..." },
            "preguicosa" => new[] { "zzz", "task? depois", "que sono" },
            "curiosa" => new[] { "o que tem ali?", "e se apertar?", "hmmm..." },
            _ => Geral
        };
        if (Random.value < 0.4f && Cerebro.Fobia == null) lista = Geral;
        return lista[Random.Range(0, lista.Length)];
    }

    public static void Atualizar()
    {
        var eu = PlayerControl.LocalPlayer;
        if (!Cerebro.Ativa || eu == null || eu.inVent)
        {
            if (bolha != null) bolha.gameObject.SetActive(false);
            return;
        }
        if (bolha == null)
        {
            if (eu.cosmetics == null || eu.cosmetics.nameText == null) return;
            bolha = Object.Instantiate(eu.cosmetics.nameText, eu.transform);
            bolha.name = "BolhaIA";
            bolha.alignment = TextAlignmentOptions.Bottom;
            bolha.enableWordWrapping = false;
            bolha.enableAutoSizing = false;
            bolha.fontSize = 2.8f;
            bolha.color = Color.white;
            bolha.rectTransform.pivot = new Vector2(0.5f, 0);
        }
        bolha.transform.localPosition = new Vector3(0, 1.4f, -5);
        // Fobia: bolha gigante, na cor odiada e tremendo
        string fobia = Cerebro.Fobia;
        bolha.fontSize = fobia != null ? 3.8f : 2.8f;
        bolha.color = fobia switch
        {
            "ciano" => Color.cyan,
            "banana" => Color.yellow,
            "coral" => new Color(1f, 0.45f, 0.45f),
            _ => Color.white
        };
        if (fobia != null)
            bolha.transform.localPosition += (Vector3)(Random.insideUnitCircle * 0.05f);
        // Troca na hora que comeca (ou para) de pensar em duto
        if (QuerDuto() != noDuto) { noDuto = !noDuto; proxima = 0; }
        // O que ela acabou de ver aparece na hora
        if (Time.time < Cerebro.GritoAte)
        {
            bolha.text = "<b><mark=#000000BB> " + Cerebro.Grito + " </mark></b>\n<size=70%>o</size>\n<size=50%>o</size>";
            bolha.gameObject.SetActive(true);
            some = Cerebro.GritoAte;
            return;
        }
        if (Time.time > proxima)
        {
            proxima = Time.time + Random.Range(6f, 8f);
            some = Time.time + 5.5f;
            bolha.text = "<b><mark=#000000BB> " + Frase() + " </mark></b>\n<size=70%>o</size>\n<size=50%>o</size>";
        }
        bolha.gameObject.SetActive(Time.time < some);
    }
}
