using System.Collections.Generic;
using UnityEngine;

namespace IaJogadora;

static class Cerebro
{
    public static bool Ativa;
    public static string Motivo = "iniciando";
    public static readonly BepInEx.Logging.ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("IA");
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
    static string ultimoMotivo = "";
    // Reuniao so conta quando o jogo chama StartMeeting
    static bool chamouReuniao, viuTela, jaTeveReuniao, impostora;
    static float chamadaEm;
    static readonly HashSet<byte> corposVistos = new();
    // Placar do chat da reuniao atual
    static readonly Dictionary<byte, int> sus = new();
    static int skips;

    public static void ComecouReuniao()
    {
        chamouReuniao = true;
        viuTela = false;
        sus.Clear();
        skips = 0;
        chamadaEm = Time.time;
    }

    static float R(float a, float b) => Random.Range(a, b);

    static void Nascer()
    {
        nasceu = true;
        coragem = R(0, 1); maldade = R(0, 1); hiperativa = R(0, 1);
        Raiva = R(0, 40); Medo = R(0, 40); Tedio = R(0, 60); Caos = R(10, 90);
        Rancor.Clear(); Rival = 255; Resumo = "nada ainda";
        fimVontade = 0; sairDuto = 0; proxBotao = 0; task = null;
        chamouReuniao = false; jaTeveReuniao = false; emReuniao = false;
        corposVistos.Clear();
    }

    public static string Nome(byte id)
    {
        var d = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
        return d != null ? d.PlayerName : "ninguem";
    }

    public static string Humor() => Sentimento() + (impostora ? " (impostora)" : " (inocente)");

    static string Sentimento()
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
        // Anota no log por que ligou ou desligou
        string motivo = !Plugin.Ligada.Value ? "desligada no config"
            : eu == null || eu.Data == null || client == null ? "sem jogador"
            : !client.IsGameStarted ? "partida nao comecou"
            : client.IsGamePublic ? "sala publica"
            : ShipStatus.Instance == null ? "sem mapa" : "ligada";
        if (motivo != ultimoMotivo)
        {
            ultimoMotivo = motivo;
            Plugin.Registro.LogInfo("IA: " + motivo);
        }
        // So funciona em sala privada
        string motivo = null;
        if (!Plugin.Ligada.Value) motivo = "desligada no config";
        else if (eu == null || eu.Data == null || client == null) motivo = "sem jogador";
        else if (ShipStatus.Instance == null || LobbyBehaviour.Instance != null) motivo = "esperando a partida";
        else if (client.IsGamePublic) motivo = "sala publica (deixe privada)";
        if (motivo != Motivo)
        {
            Motivo = motivo;
            Log.LogInfo(motivo == null ? "IA no controle" : "IA parada: " + motivo);
        }
        Ativa = motivo == null;
        if (!Ativa) { nasceu = false; return; }
        if (!nasceu) Nascer();

        impostora = eu.Data.Role != null && eu.Data.Role.IsImpostor;
        if (chamouReuniao)
        {
            var tela = Object.FindObjectOfType<MeetingHud>();
            if (tela != null) { viuTela = true; Reuniao(eu, tela); return; }
            Direcao = Vector2.zero;
            if (!viuTela && Time.time < chamadaEm + 8) return;
            chamouReuniao = false; jaTeveReuniao = true;
            corposVistos.Clear();
            fimVontade = 0;
        }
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
        if (Plugin.Botao.Value && jaTeveReuniao && !eu.Data.IsDead && eu.RemainingEmergencies > 0
            && Time.time > proxBotao && R(0, 100) < Caos / 12f)
        {
            proxBotao = Time.time + 60;
            Vontade = "apertei o botao pq sim";
            eu.CmdReportDeadBody(null);
        }
        else if (Plugin.Dutar.Value && !eu.Data.IsDead && sorte < (impostora ? 22 : 6)) Entrar(eu);
        else if (sorte < (impostora ? 55 : 30)) Vontade = (impostora ? "cacando " : "seguindo ") + Nome(alvo);
        else if (!impostora && sorte < 45) { Vontade = "fugindo de " + Nome(alvo); Medo += 25 * (1 - coragem); }
        else if (!impostora && sorte < 52) Vontade = "encarando o nada";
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
        Vontade = impostora ? "fingindo task" : "indo fazer task";
        fimVontade = Time.time + 20;
    }

    static void Agir(PlayerControl eu)
    {
        Vector2 pos = eu.transform.position;
        var p = Vivo(alvo);
        if ((Vontade.StartsWith("seguindo") || Vontade.StartsWith("cacando")) && p != null) destino = p.transform.position;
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
                if (!impostora) eu.RpcCompleteTask(task.Id);
                Tedio = 0; task = null; fimVontade = 0;
            }
        }

        if (!eu.Data.IsDead) Atacar(eu, pos);
    }

    static void Atacar(PlayerControl eu, Vector2 pos)
    {
        // Corpo perto: inocente quase sempre reporta, impostora quase sempre foge
        foreach (var corpo in Object.FindObjectsOfType<DeadBody>())
        {
            if (Vector2.Distance(pos, corpo.TruePosition) > 1.5f) continue;
            if (!corposVistos.Add(corpo.ParentId)) continue;
            Medo = impostora ? 40 : 90;
            if (R(0, 1) < (impostora ? 0.15f : 0.85f))
            {
                Vontade = impostora ? "vou me auto reportar" : "ACHEI UM CORPO";
                eu.CmdReportDeadBody(GameData.Instance.GetPlayerById(corpo.ParentId));
                return;
            }
            Vontade = "nao vi nada...";
            destino = pos + Random.insideUnitCircle.normalized * 8f;
            task = null; fimVontade = Time.time + 6;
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
                // foge depois de matar
                task = null; fimVontade = Time.time + 5;
                alvo = p.PlayerId;
                destino = pos + Random.insideUnitCircle.normalized * 10f;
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

    static void Reuniao(PlayerControl eu, MeetingHud tela)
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
        byte maisSus = 255;
        int pontos = 0;
        foreach (var par in sus)
        {
            var c = Vivo(par.Key);
            if (c == null || par.Value <= pontos) continue;
            if (impostora && c.Data.Role != null && c.Data.Role.IsImpostor) continue;
            maisSus = par.Key;
            pontos = par.Value;
        }

        if (skips > pontos) voto = 253;
        else if (maisSus != 255) voto = maisSus;
        else
        {
            // Ninguem falou nada: decide sozinha
            if (Rival != 255 && Vivo(Rival) != null && R(0, 100) < 30 + Raiva) voto = Rival;
            else if (R(0, 100) < Caos) voto = Sortear(eu);
            // impostora nunca vota no parceiro e pula menos
            if (impostora && voto == 253 && R(0, 100) < 60) voto = Sortear(eu);
            if (impostora && voto != 253)
            {
                var escolhido = Vivo(voto);
                if (escolhido == null || (escolhido.Data.Role != null && escolhido.Data.Role.IsImpostor)) voto = 253;
            }
            if (voto == 255) voto = 253;
        }

        Vontade = voto == 253 ? "pulei o voto" : "votei em " + Nome(voto);
        tela.CmdCastVote(eu.PlayerId, voto);
    }

    // Nomes das cores na ordem do jogo
    static readonly string[] Cores = { "vermelho", "azul", "verde", "rosa", "laranja", "amarelo", "preto",
        "branco", "roxo", "marrom", "ciano", "lima", "vinho", "rose", "banana", "cinza", "bege", "coral" };
    static readonly string[] Acusa = { "sus", "foi", "matou", "vota", "impostor", "mentiu", "dutou", "kick", "burro", "noob" };
    // Palavras de paz: com meu nome ou cor, nao gera rancor
    static readonly string[] Paz = { "ino", "inocente", "salve", "gosto" };

    static void ContarChat(PlayerControl eu, string t)
    {
        var palavras = t.Split(new[] { ' ', ',', '.', '!', '?' }, System.StringSplitOptions.RemoveEmptyEntries);
        bool temSus = false;
        foreach (var palavra in palavras)
        {
            if (palavra == "skip" || palavra == "skipa" || palavra == "pula" || palavra == "pular") skips++;
            if (palavra.StartsWith("sus")) temSus = true;
        }
        if (!temSus) return;

        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p.PlayerId == eu.PlayerId || p.Data == null || p.Data.IsDead) continue;
            int cor = p.Data.DefaultOutfit.ColorId;
            string nome = p.Data.PlayerName.ToLowerInvariant();
            bool citado = (nome.Length >= 3 && t.Contains(nome))
                          || (cor >= 0 && cor < Cores.Length && System.Array.IndexOf(palavras, Cores[cor]) >= 0);
            if (!citado) continue;
            sus.TryGetValue(p.PlayerId, out var n);
            sus[p.PlayerId] = n + 1;
        }
    }

    public static void LerChat(PlayerControl quem, string texto)
    {
        var eu = PlayerControl.LocalPlayer;
        if (!Ativa || quem == null || eu == null || quem.PlayerId == eu.PlayerId || string.IsNullOrEmpty(texto)) return;
        string t = texto.ToLowerInvariant();
        if (chamouReuniao && quem.Data != null && !quem.Data.IsDead) ContarChat(eu, t);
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
