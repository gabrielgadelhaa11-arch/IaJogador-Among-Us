using System.Collections.Generic;
using UnityEngine;

namespace IaJogadora;

static class Cerebro
{
    public static bool Ativa;
    public static Vector2 Direcao;
    public static string Vontade = "acordando", Resumo = "nada ainda";
    public static float Raiva, Medo, Tedio, Caos;
    public static byte Rival = 255;

    static readonly Dictionary<byte, float> Rancor = new();
    static float coragem, maldade, hiperativa;
    static float fimVontade, checarParede, sairDuto, votarEm, proxTask, proxBotao;
    static byte alvo = 255;
    static Vector2 destino, ultimaPos;
    static bool nasceu, emReuniao, votou;
    static PlayerTask task;

    static float R(float a, float b) => Random.Range(a, b);

    static void Nascer()
    {
        nasceu = true;
        coragem = R(0, 1); maldade = R(0, 1); hiperativa = R(0, 1);
        Raiva = R(0, 40); Medo = R(0, 40); Tedio = R(0, 60); Caos = R(10, 90);
        Rancor.Clear(); Rival = 255; Resumo = "nada ainda";
        fimVontade = 0; sairDuto = 0;
    }

    public static string Nome(byte id)
    {
        var d = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
        return d != null ? d.PlayerName : "ninguem";
    }

    public static string Humor()
    {
        float max = Mathf.Max(Raiva, Mathf.Max(Medo, Mathf.Max(Tedio, Caos)));
        if (max < 35) return "de boa";
        if (max == Raiva) return "COM RAIVA";
        if (max == Medo) return "com medo";
        if (max == Tedio) return "entediada";
        return "surtada";
    }

    public static void Atualizar()
    {
        var eu = PlayerControl.LocalPlayer;
        var client = AmongUsClient.Instance;
        // So funciona em sala privada
        Ativa = Plugin.Ligada.Value && eu != null && eu.Data != null && client != null
                && client.IsGameStarted && !client.IsGamePublic && ShipStatus.Instance != null;
        if (!Ativa) { nasceu = false; return; }
        if (!nasceu) Nascer();

        if (MeetingHud.Instance != null) { Reuniao(eu); return; }
        emReuniao = false;
        if (ExileController.Instance != null) return;

        float dt = Time.deltaTime;
        Raiva = Mathf.Clamp(Raiva - dt * 0.5f, 0, 100);
        Medo = Mathf.Clamp(Medo - dt, 0, 100);
        Tedio = Mathf.Clamp(Tedio + dt * 2f, 0, 100);
        Caos = Mathf.Clamp(Caos + R(-30f, 30f) * dt, 0, 100);

        if (eu.inVent) { Duto(eu); return; }
        if (!eu.moveable) return;

        if (Time.time > fimVontade) Escolher(eu);
        Agir(eu);
    }

    static PlayerControl Vivo(byte id)
    {
        foreach (var p in PlayerControl.AllPlayerControls)
            if (p.PlayerId == id && p.Data != null && !p.Data.IsDead && !p.Data.Disconnected) return p;
        return null;
    }

    static byte Sortear(PlayerControl eu)
    {
        var lista = new List<byte>();
        foreach (var p in PlayerControl.AllPlayerControls)
            if (p.PlayerId != eu.PlayerId && p.Data != null && !p.Data.IsDead) lista.Add(p.PlayerId);
        return lista.Count == 0 ? (byte)255 : lista[Random.Range(0, lista.Count)];
    }

    static void Escolher(PlayerControl eu)
    {
        fimVontade = Time.time + R(3, 14) * (1.3f - hiperativa);
        task = null;
        alvo = Sortear(eu);
        if (Rival != 255 && Vivo(Rival) != null && R(0, 100) < Raiva) alvo = Rival;

        int sorte = Random.Range(0, 100);
        if (Plugin.Botao.Value && !eu.Data.IsDead && eu.RemainingEmergencies > 0
            && Time.time > proxBotao && R(0, 100) < Caos / 12f)
        {
            proxBotao = Time.time + 60;
            Vontade = "apertei o botao pq sim";
            eu.CmdReportDeadBody(null);
        }
        else if (Plugin.Dutar.Value && !eu.Data.IsDead && sorte < 12) Entrar(eu);
        else if (sorte < 35) Vontade = "seguindo " + Nome(alvo);
        else if (sorte < 45) { Vontade = "fugindo de " + Nome(alvo); Medo += 25 * (1 - coragem); }
        else if (sorte < 55) Vontade = "encarando o nada";
        else if (sorte < 75) ProcurarTask(eu);
        else
        {
            Vontade = "passeando";
            destino = (Vector2)eu.transform.position + Random.insideUnitCircle * 8f;
        }
    }

    static void ProcurarTask(PlayerControl eu)
    {
        var lista = new List<PlayerTask>();
        for (int i = 0; i < eu.myTasks.Count; i++)
        {
            var t = eu.myTasks[i];
            if (t != null && !t.IsComplete && t.TryCast<NormalPlayerTask>() != null
                && t.Locations != null && t.Locations.Count > 0) lista.Add(t);
        }
        if (lista.Count == 0) { Vontade = "passeando"; destino = Random.insideUnitCircle * 10f; return; }
        task = lista[Random.Range(0, lista.Count)];
        destino = task.Locations[0];
        proxTask = 0;
        Vontade = "indo fazer task";
        fimVontade = Time.time + 20;
    }

    static void Agir(PlayerControl eu)
    {
        Vector2 pos = eu.transform.position;
        var p = Vivo(alvo);
        if (Vontade.StartsWith("seguindo") && p != null) destino = p.transform.position;
        if (Vontade.StartsWith("fugindo") && p != null) destino = pos + (pos - (Vector2)p.transform.position);

        Vector2 falta = destino - pos;
        bool parada = Vontade.StartsWith("encarando") || falta.magnitude < 0.6f;

        // Presa na parede: vira pra outro lado
        if (Time.time > checarParede)
        {
            checarParede = Time.time + 1f;
            if (!parada && Vector2.Distance(pos, ultimaPos) < 0.3f)
            {
                destino = pos + Random.insideUnitCircle.normalized * 4f;
                if (task == null) Vontade = "desviando da parede";
            }
            else if (task != null && Vector2.Distance(pos, destino) > 0.6f) destino = task.Locations[0];
            ultimaPos = pos;
        }
        Direcao = parada ? Vector2.zero : falta.normalized;

        if (task != null && Vector2.Distance(pos, task.Locations[0]) < 0.8f)
        {
            Direcao = Vector2.zero;
            if (proxTask == 0) proxTask = Time.time + R(2, 6);
            else if (Time.time > proxTask)
            {
                eu.RpcCompleteTask(task.Id);
                Tedio = 0; task = null; fimVontade = 0;
            }
        }

        if (!eu.Data.IsDead) Atacar(eu, pos);
    }

    static void Atacar(PlayerControl eu, Vector2 pos)
    {
        // Corpo perto: reporta (ou finge que nao viu)
        foreach (var corpo in Object.FindObjectsOfType<DeadBody>())
        {
            if (Vector2.Distance(pos, corpo.TruePosition) > 1.5f) continue;
            Medo = 90;
            if (R(0, 1) < 0.02f) { eu.CmdReportDeadBody(GameData.Instance.GetPlayerById(corpo.ParentId)); return; }
        }
        if (!Plugin.Matar.Value || eu.Data.Role == null || !eu.Data.Role.IsImpostor || eu.killTimer > 0) return;
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == eu || p.Data == null || p.Data.IsDead || p.inVent || p.Data.Role == null || p.Data.Role.IsImpostor) continue;
            if (Vector2.Distance(pos, p.transform.position) > 1.2f) continue;
            if (R(0, 1) < 0.01f + maldade * 0.03f + (p.PlayerId == Rival ? 0.05f : 0))
            {
                Vontade = "PEGUEI " + p.Data.PlayerName;
                eu.CmdCheckMurder(p);
                return;
            }
        }
    }

    static void Entrar(PlayerControl eu)
    {
        var dutos = ShipStatus.Instance.AllVents;
        var v = dutos[Random.Range(0, dutos.Length)];
        Vontade = "sumi no duto";
        Direcao = Vector2.zero;
        eu.NetTransform.RpcSnapTo(v.transform.position);
        eu.MyPhysics.RpcEnterVent(v.Id);
        sairDuto = Time.time + R(2, 7);
    }

    static void Duto(PlayerControl eu)
    {
        if (sairDuto == 0 || Time.time < sairDuto) return;
        var dutos = ShipStatus.Instance.AllVents;
        var v = dutos[Random.Range(0, dutos.Length)];
        eu.NetTransform.RpcSnapTo(v.transform.position);
        eu.MyPhysics.RpcExitVent(v.Id);
        sairDuto = 0;
        fimVontade = 0;
    }

    static void Reuniao(PlayerControl eu)
    {
        Direcao = Vector2.zero;
        sairDuto = 0;
        if (!emReuniao)
        {
            emReuniao = true; votou = false;
            votarEm = Time.time + R(20, 40);
            Vontade = "pensando no voto";
        }
        if (votou || eu.Data.IsDead || Time.time < votarEm) return;
        votou = true;
        byte voto = 253; // pular
        if (Rival != 255 && Vivo(Rival) != null && R(0, 100) < 30 + Raiva) voto = Rival;
        else if (R(0, 100) < Caos) voto = Sortear(eu);
        if (voto == 255) voto = 253;
        Vontade = voto == 253 ? "pulei o voto" : "votei em " + Nome(voto);
        MeetingHud.Instance.CmdCastVote(eu.PlayerId, voto);
    }

    // Nomes das cores na ordem do jogo
    static readonly string[] Cores = { "vermelho", "azul", "verde", "rosa", "laranja", "amarelo", "preto",
        "branco", "roxo", "marrom", "ciano", "lima", "vinho", "rose", "banana", "cinza", "bege", "coral" };
    static readonly string[] Acusa = { "sus", "foi", "matou", "vota", "impostor", "mentiu", "dutou", "kick", "burro", "noob" };
    // Palavras de paz: com meu nome ou cor, nao gera rancor
    static readonly string[] Paz = { "ino", "inocente", "salve", "gosto" };

    public static void LerChat(PlayerControl quem, string texto)
    {
        var eu = PlayerControl.LocalPlayer;
        if (!Ativa || quem == null || eu == null || quem.PlayerId == eu.PlayerId || string.IsNullOrEmpty(texto)) return;
        string t = texto.ToLowerInvariant();
        int cor = eu.Data.DefaultOutfit.ColorId;
        bool sobreMim = t.Contains(eu.Data.PlayerName.ToLowerInvariant())
                        || (cor >= 0 && cor < Cores.Length && t.Contains(Cores[cor]));
        if (!sobreMim) return;

        var palavras = t.Split(new[] { ' ', ',', '.', '!', '?' }, System.StringSplitOptions.RemoveEmptyEntries);
        bool acusou = false, amigavel = false, negou = false;
        for (int i = 0; i < palavras.Length; i++)
        {
            if (System.Array.IndexOf(Acusa, palavras[i]) >= 0) acusou = true;
            if (System.Array.IndexOf(Paz, palavras[i]) < 0) continue;
            // "nao gosto" e "nao e inocente" nao contam como paz
            bool nao = false;
            for (int j = System.Math.Max(0, i - 2); j < i; j++)
                if (palavras[j] == "nao" || palavras[j] == "não" || palavras[j] == "n") nao = true;
            if (nao) negou = true;
            else amigavel = true;
        }
        if (negou) acusou = true;

        if (amigavel && !negou)
        {
            Raiva = Mathf.Clamp(Raiva - 20, 0, 100);
            Rancor.Remove(quem.PlayerId);
            if (Rival == quem.PlayerId) Rival = 255;
            Resumo = quem.Data.PlayerName + " foi de boa comigo";
            return;
        }

        byte id = quem.PlayerId;
        Rancor.TryGetValue(id, out var r);
        Rancor[id] = r + (acusou ? 3 : 1);
        if (Rival == 255 || !Rancor.ContainsKey(Rival) || Rancor[id] > Rancor[Rival]) Rival = id;
        Raiva = Mathf.Clamp(Raiva + (acusou ? 35 : 8), 0, 100);
        Resumo = quem.Data.PlayerName + (acusou ? " me acusou" : " falou de mim");
    }
}
