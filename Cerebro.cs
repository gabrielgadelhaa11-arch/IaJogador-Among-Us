using System.Collections.Generic;
using AmongUs.GameOptions;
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
        fobia = null; Rival = 255;
        liberada = false; viuIntro = false; nasceuEm = Time.time;
        NovaEmocao();
        Rancor.Clear(); Resumo = "nada ainda";
        fimVontade = 0; sairDuto = 0; proxBotao = 0; task = null;
        chamouReuniao = false; jaTeveReuniao = false; emReuniao = false;
        corposVistos.Clear();
        barulhentos.Clear();
        noDuto.Clear();
        GritoAte = 0;
        meusMortos.Clear();
        carimbado = 255;
        Memoria.Limpar();
        Caminho.Esquecer();
        Sabotagem.Nova();
        proxCarimbo = Time.time + 30;
    }

    public static string Nome(byte id)
    {
        var d = GameData.Instance != null ? GameData.Instance.GetPlayerById(id) : null;
        return d != null ? d.PlayerName : "ninguem";
    }

    // nome, raiva, medo, tedio, caos
    static readonly (string nome, int raiva, int medo, int tedio, int caos)[] Emocoes =
    {
        ("de boa", 5, 5, 20, 20), ("COM RAIVA", 85, 10, 5, 45), ("com medo", 10, 85, 0, 30),
        ("surtada", 40, 20, 10, 95), ("paranoica", 45, 75, 0, 50), ("feliz", 0, 0, 5, 40),
        ("carente", 5, 40, 30, 15), ("vingativa", 75, 0, 10, 35), ("preguicosa", 5, 5, 60, 5),
        ("curiosa", 10, 15, 25, 55)
    };
    static int emocao = -1;
    // Fobia: null = raiva normal. Senao "ciano", "banana" ou "coral"
    static string fobia;
    static bool ciano => fobia != null;
    static bool liberada, viuIntro;
    static float nasceuEm, proxMatar;

    // Tempo de recarga configurado na sala
    static float Recarga() =>
        GameOptionsManager.Instance.CurrentGameOptions.GetFloat(FloatOptionNames.KillCooldown);
    static float proxCarimbo;

    static string FobiaDe(PlayerControl p) => p == null ? null : p.Data.DefaultOutfit.ColorId switch
    {
        10 => "ciano",
        14 => "banana",
        17 => "coral",
        _ => null
    };

    static float surtoAte;
    public static string Fobia => Ativa ? fobia : null;
    // Na fobia ela corre mais
    public static float Pressa => fobia != null ? 1.25f : 1f;

    // So liga se ela ja estiver com raiva dessa cor; dura ate a pessoa morrer
    static void ConferirCiano()
    {
        var rival = Rival == 255 ? null : Vivo(Rival);
        var cor = FobiaDe(rival);
        if (fobia != null)
        {
            if (cor != fobia) { Vontade = "paz... sem " + fobia; fobia = null; }
            else Raiva = 100;
            return;
        }
        if (cor == null || (cor != "banana" && Raiva < 35)) return;
        fobia = cor;
        surtoAte = Time.time + 2; // trava e treme antes de partir pra cima
        Grito = cor.ToUpperInvariant() + "...";
        GritoAte = surtoAte;
        Raiva = 100;
        fimVontade = 0;
        Vontade = cor.ToUpperInvariant() + ".";
    }

    static void NovaEmocao()
    {
        int n = Random.Range(0, Emocoes.Length);
        if (n == emocao) n = (n + 1) % Emocoes.Length;
        emocao = n;
        var e = Emocoes[n];
        Raiva = e.raiva; Medo = e.medo; Tedio = e.tedio; Caos = e.caos;
        // Quando ja nasce brava, as vezes cisma com alguem
        if (e.raiva >= 75 && (Rival == 255 || Vivo(Rival) == null) && Random.value < 0.5f)
            Rival = Sortear(PlayerControl.LocalPlayer);
    }

    public static string Humor() =>
        (ciano ? fobia.ToUpperInvariant() + "FOBIA" : emocao < 0 ? "de boa" : Emocoes[emocao].nome) + (impostora ? " (impostora)" : " (inocente)");

    public static void Atualizar()
    {
        var eu = PlayerControl.LocalPlayer;
        var client = AmongUsClient.Instance;
        if (eu != null && eu.Data != null && !eu.Data.IsDead && eu.Collider != null
            && (!Ativa || chamouReuniao)) eu.Collider.enabled = true;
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

        // Espera a animacao de inicio acabar antes de se mexer
        if (!liberada)
        {
            Direcao = Vector2.zero;
            if (Object.FindObjectOfType<IntroCutscene>() != null) { viuIntro = true; return; }
            if (!viuIntro && Time.time < nasceuEm + 12) return;
            liberada = true;
            if (Lobby.Rival != 255) Raiva = Mathf.Max(Raiva, 60);
            proxMatar = Time.time + Mathf.Min(10f, Recarga());
        }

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
            NovaEmocao();
            proxCarimbo = Time.time + 20;
            carimbado = 255;
            if (Rival == 255 && Random.value < 0.5f) Rival = Sortear(eu);
            Memoria.Limpar();
        }
        emReuniao = false;
        if (ExileController.Instance != null) { proxMatar = Time.time + Recarga(); return; }

        if (eu.inVent) { Duto(eu); return; }
        if (!eu.moveable) return;

        // Sabotagem vem antes de qualquer vontade
        var sabotagem = Sabotagem.Atual(eu);
        if (sabotagem != null && !impostora && !eu.Data.IsDead && !ciano)
        {
            task = null;
            fimVontade = 0;
            Sabotagem.Resolver(eu, sabotagem);
            Atacar(eu, eu.GetTruePosition()); // continua achando corpos
            return;
        }
        if (sabotagem == null && impostora && !eu.Data.IsDead) Sabotagem.Causar();

        // Nao devolve a parede enquanto ela estiver dentro de uma
        bool dentroDaParede = !eu.Data.IsDead && eu.Collider != null && !eu.Collider.enabled
                              && !Caminho.PontoLivre(eu.GetTruePosition());
        if (dentroDaParede) { acao = Acao.Atravessar; fimVontade = Mathf.Max(fimVontade, Time.time + 0.5f); }
        if (!jaTeveReuniao) Rival = Lobby.Rival; // antes da reuniao, so a rixa do lobby
        ConferirCiano();
        Memoria.Anotar(eu);
        if (!eu.Data.IsDead) Observar(eu);
        if (Time.time > fimVontade) Escolher(eu);
        Agir(eu);
        if (!eu.Data.IsDead && eu.Collider != null)
        {
            if (acao == Acao.Atravessar) eu.Collider.enabled = false;
            else if (Caminho.PontoLivre(eu.GetTruePosition())) eu.Collider.enabled = true;
        }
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

    enum Acao
    {
        Passear, Seguir, Fugir, Encarar, Task, Rodear, Dancar, Tremer, Circulos, IrNoBotao,
        Imitar, Vigiar, VisitarDuto, Stalkear, Espiar, Patrulhar, Enturmar, Isolar, Bloquear,
        Visitar, Atravessar, Cacar, ApertarBotao, IrDutar, IrCorpo
    }
    static Acao acao;
    static Vector2 pontoA, pontoB;
    static float proxCorpo;

    static Vector2 DutoAleatorio()
    {
        var dutos = ShipStatus.Instance.AllVents;
        return dutos[Random.Range(0, dutos.Length)].transform.position;
    }

    static Acao Sorteio()
    {
        if (ciano)
        {
            Acao[] caca = { Acao.Stalkear, Acao.Bloquear, Acao.Rodear, Acao.Espiar };
            return caca[Random.Range(0, caca.Length)];
        }
        // Cada emocao gosta mais de certas acoes (60% das vezes)
        Acao[] favoritas = Emocoes[emocao].nome switch
        {
            "COM RAIVA" => new[] { Acao.Stalkear, Acao.Bloquear, Acao.Rodear, Acao.Encarar },
            "com medo" => new[] { Acao.Fugir, Acao.Isolar, Acao.Tremer, Acao.Enturmar },
            "surtada" => new[] { Acao.Circulos, Acao.Dancar, Acao.Rodear, Acao.IrNoBotao },
            "paranoica" => new[] { Acao.Espiar, Acao.Vigiar, Acao.Fugir, Acao.VisitarDuto },
            "feliz" => new[] { Acao.Dancar, Acao.Imitar, Acao.Seguir, Acao.Visitar },
            "carente" => new[] { Acao.Seguir, Acao.Enturmar, Acao.Imitar, Acao.Rodear },
            "vingativa" => new[] { Acao.Stalkear, Acao.Espiar, Acao.Bloquear, Acao.Seguir },
            "preguicosa" => new[] { Acao.Encarar, Acao.Vigiar, Acao.Task, Acao.IrNoBotao },
            "curiosa" => new[] { Acao.Patrulhar, Acao.VisitarDuto, Acao.Visitar, Acao.Espiar },
            _ => new[] { Acao.Task, Acao.Passear, Acao.Patrulhar, Acao.Visitar }
        };
        if (impostora && Random.value < 0.35f) return Acao.Cacar;
        if (!impostora && Random.value < 0.25f) return Acao.Task;
        if (Random.value < 0.6f) return favoritas[Random.Range(0, favoritas.Length)];
        return (Acao)Random.Range(0, (int)Acao.Cacar);
    }

    static void Escolher(PlayerControl eu)
    {
        fimVontade = Time.time + R(5, 12) * (1.3f - hiperativa);
        task = null;
        Caminho.Limpar();
        alvo = Sortear(eu);
        if (Rival != 255 && Vivo(Rival) != null && (ciano || R(0, 100) < Raiva)) alvo = Rival;
        Vector2 pos = eu.GetTruePosition();

        if (!ciano && Plugin.Botao.Value && jaTeveReuniao && !eu.Data.IsDead && eu.RemainingEmergencies > 0
            && Time.time > proxBotao && R(0, 100) < Caos / 12f)
        {
            var botao = AcharBotao();
            if (botao != null && Sabotagem.Atual(eu) == null)
            {
                proxBotao = Time.time + 60;
                acao = Acao.ApertarBotao;
                destino = botao.transform.position;
                Vontade = "vou apertar o botao pq sim";
                fimVontade = Time.time + 30;
                return;
            }
        }
        if (!ciano && Plugin.Dutar.Value && !eu.Data.IsDead && Random.Range(0, 100) < (impostora ? 7 : 2))
        {
            // Anda ate o duto mais perto antes de entrar
            var duto = DutoPerto(pos);
            acao = Acao.IrDutar;
            destino = duto.transform.position;
            Vontade = "indo dutar";
            fimVontade = Time.time + 25;
            return;
        }

        acao = Sorteio();
        // Atravessar parede e raro
        if (acao == Acao.Atravessar) acao = Acao.Passear;
        if (!eu.Data.IsDead && Random.value < 0.005f) acao = Acao.Atravessar;
        if (CarimboPronto(eu) && Random.value < 0.7f) { acao = Acao.Stalkear; alvo = Rival; }
        string nome = Nome(alvo);
        destino = pos + Random.insideUnitCircle * 6f;
        switch (acao)
        {
            case Acao.Seguir: Vontade = "seguindo " + nome; break;
            case Acao.Cacar: Vontade = "cacando " + nome; break;
            case Acao.Fugir: Vontade = "fugindo de " + nome; break;
            case Acao.Encarar: Vontade = "encarando o nada"; break;
            case Acao.Task: ProcurarTask(eu); break;
            case Acao.Rodear: Vontade = "rodando em volta de " + nome; break;
            case Acao.Dancar: Vontade = "dancando"; pontoA = pos; break;
            case Acao.Tremer: Vontade = "tremendo"; break;
            case Acao.Circulos: Vontade = "correndo em circulos"; pontoA = pos; break;
            case Acao.IrNoBotao: Vontade = "indo olhar o botao"; destino = ShipStatus.Instance.MeetingSpawnCenter; break;
            case Acao.Imitar: Vontade = "imitando " + nome; break;
            case Acao.Vigiar: Vontade = "vigiando um duto"; destino = DutoAleatorio() + Vector2.down * 1.2f; break;
            case Acao.VisitarDuto: Vontade = "cheirando um duto"; destino = DutoAleatorio(); break;
            case Acao.Stalkear: Vontade = "grudada em " + nome; break;
            case Acao.Espiar: Vontade = "espiando " + nome; break;
            case Acao.Patrulhar: Vontade = "patrulhando"; pontoA = DutoAleatorio(); pontoB = DutoAleatorio(); destino = pontoA; break;
            case Acao.Enturmar: Vontade = "indo pro bonde"; break;
            case Acao.Isolar: Vontade = "querendo ficar sozinha"; destino = DutoAleatorio(); break;
            case Acao.Bloquear: Vontade = "fechando o caminho de " + nome; break;
            case Acao.Visitar: Vontade = "indo falar oi pra " + nome; break;
            case Acao.Atravessar:
                Vontade = "parede? que parede?";
                var quem = Vivo(alvo);
                destino = quem != null ? quem.GetTruePosition() : DutoAleatorio();
                fimVontade = Time.time + 6;
                break;
            default: Vontade = "passeando"; destino = pos + Random.insideUnitCircle * 10f; break;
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
        if (lista.Count == 0) { acao = Acao.Passear; Vontade = "passeando"; return; }
        task = lista[Random.Range(0, lista.Count)];
        destino = task.Locations[0];
        proxTask = 0;
        Vontade = impostora ? "fingindo task" : "indo fazer task";
        fimVontade = Time.time + 35;
    }

    static void Agir(PlayerControl eu)
    {
        Vector2 pos = eu.GetTruePosition();
        var p = Vivo(alvo);
        Vector2 outro = p != null ? p.GetTruePosition() : pos;
        bool direto = false; // movimento curto, sem calcular caminho
        float perto = 0.5f;

        switch (acao)
        {
            case Acao.Atravessar: direto = true; break;
            case Acao.Seguir: destino = outro; perto = 0.9f; break;
            case Acao.Cacar: destino = outro; break;
            case Acao.Stalkear: destino = outro; perto = 0.4f; break;
            case Acao.Espiar: destino = outro; perto = 2.8f; break;
            case Acao.Visitar: destino = outro; perto = 1f; break;
            case Acao.Fugir: if (p != null) destino = pos + (pos - outro).normalized * 3f; break;
            case Acao.Rodear:
                destino = outro + new Vector2(Mathf.Cos(Time.time * 3), Mathf.Sin(Time.time * 3));
                direto = Vector2.Distance(pos, outro) < 2f; perto = 0.1f; break;
            case Acao.Imitar:
                if (p != null && Vector2.Distance(pos, outro) < 3f) { destino = pos + p.MyPhysics.body.velocity; direto = true; perto = 0.2f; }
                else destino = outro;
                break;
            case Acao.Bloquear:
                destino = p != null ? outro + p.MyPhysics.body.velocity.normalized : pos; perto = 0.2f; break;
            case Acao.Dancar:
                destino = pontoA + Vector2.right * (Mathf.Sin(Time.time * 8) > 0 ? 0.6f : -0.6f); direto = true; perto = 0.1f; break;
            case Acao.Tremer:
                destino = pos + Random.insideUnitCircle; direto = true; break;
            case Acao.Circulos:
                destino = pontoA + new Vector2(Mathf.Cos(Time.time * 4), Mathf.Sin(Time.time * 4)); direto = true; perto = 0.1f; break;
            case Acao.Patrulhar:
                if (Vector2.Distance(pos, destino) < 1f) destino = destino == pontoA ? pontoB : pontoA;
                break;
            case Acao.Enturmar:
                Vector2 soma = Vector2.zero; int n = 0;
                foreach (var q in PlayerControl.AllPlayerControls)
                    if (q != eu && q.Data != null && !q.Data.IsDead) { soma += q.GetTruePosition(); n++; }
                if (n > 0) destino = soma / n;
                perto = 1f; break;
        }
        if (task != null) destino = task.Locations[0];

        Vector2 falta = destino - pos;
        bool parada = acao == Acao.Encarar || falta.magnitude < perto;

        // Travou: marca como parede e procura outro caminho
        if (Time.time > checarParede)
        {
            checarParede = Time.time + 1f;
            if (!parada && !direto && !eu.Data.IsDead && Vector2.Distance(pos, ultimaPos) < 0.2f)
                Caminho.Bloquear(pos + Direcao * 0.35f);
            ultimaPos = pos;
        }
        // Fantasma atravessa tudo, entao vai reto
        Direcao = parada ? Vector2.zero
            : direto || eu.Data.IsDead ? falta.normalized
            : Caminho.Direcao(pos, destino);

        if (task != null && Vector2.Distance(pos, task.Locations[0]) < 1.1f)
        {
            Direcao = Vector2.zero;
            if (proxTask == 0) { proxTask = Time.time + R(2, 6); fimVontade = proxTask + 2; }
            else if (Time.time > proxTask)
            {
                if (!impostora) task.TryCast<NormalPlayerTask>()?.NextStep();
                task = null; fimVontade = 0;
            }
        }

        // Na fobia ela treme de raiva perto da pessoa (na raiva normal nao)
        var odiado = ciano ? Vivo(Rival) : null;
        if (odiado != null && Vector2.Distance(pos, odiado.GetTruePosition()) < 1.5f && Time.time % 2f < 0.7f)
            Direcao = Time.time % 0.16f < 0.08f ? Vector2.left : Vector2.right;

        if (ciano && Time.time < surtoAte)
            Direcao = Time.time % 0.12f < 0.06f ? Vector2.left : Vector2.right;

        if (acao == Acao.IrDutar && Vector2.Distance(pos, destino) < 0.9f) { Entrar(eu); return; }
        if (acao == Acao.ApertarBotao && Vector2.Distance(pos, destino) < 1.3f)
        {
            Direcao = Vector2.zero;
            Vontade = "apertei o botao pq sim";
            acao = Acao.Passear;
            eu.CmdReportDeadBody(null);
            return;
        }

        if (!eu.Data.IsDead) Atacar(eu, pos);
    }

    static byte carimbado = 255;

    public static string Grito = "";
    public static float GritoAte;
    static readonly HashSet<byte> noDuto = new();

    // Algo que ela ve: alguem entrando no duto
    static void Observar(PlayerControl eu)
    {
        Vector2 pos = eu.GetTruePosition();
        float visao = ShipStatus.Instance.CalculateLightRadius(eu.Data);
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == eu || p.Data == null || p.Data.IsDead) continue;
            if (!p.inVent) { noDuto.Remove(p.PlayerId); continue; }
            if (!noDuto.Add(p.PlayerId) || impostora) continue;
            Vector2 onde = p.GetTruePosition();
            if (Vector2.Distance(pos, onde) > visao
                || PhysicsHelpers.AnythingBetween(pos, onde, Constants.ShadowMask, false)) continue;
            if (jaTeveReuniao) Rival = p.PlayerId;
            Raiva = Mathf.Clamp(Raiva + 40, 0, 100);
            Resumo = "vi " + p.Data.PlayerName + " no duto";
            Grito = "EU VI " + p.Data.PlayerName + " NO DUTO!";
            GritoAte = Time.time + 5;
            Vontade = Grito;
            // Fica pulando de um lado pro outro, bem estranho
            acao = Acao.Dancar;
            pontoA = pos;
            task = null;
            fimVontade = Time.time + 4;
        }
    }

    static bool CarimboPronto(PlayerControl eu) =>
        !impostora && !eu.Data.IsDead && carimbado == 255 && Rival != 255 && Vivo(Rival) != null
        && Time.time >= proxCarimbo;

    public static string EstadoCarimbo()
    {
        var eu = PlayerControl.LocalPlayer;
        if (impostora || eu == null || eu.Data == null || eu.Data.IsDead) return "";
        if (carimbado != 255) return "Carimbado: " + Nome(carimbado) + "\n";
        return Rival == 255 ? "Carimbo: sem rixa\n" : "Carimbo: PRONTO\n";
    }

    // Em vez de matar, ela carimba a rixa como SUS e vota nela
    static void Carimbar(PlayerControl eu, Vector2 pos)
    {
        if (!CarimboPronto(eu)) return;
        var p = Vivo(Rival);
        if (p.inVent || Vector2.Distance(pos, p.GetTruePosition()) > 1.2f) return;
        carimbado = Rival;
        proxCarimbo = Time.time + 20;
        Vontade = "CARIMBEI " + p.Data.PlayerName + " COMO SUS";
        acao = Acao.Dancar;
        pontoA = pos;
        task = null;
        fimVontade = Time.time + 4;
    }

    static readonly HashSet<byte> barulhentos = new();
    static byte corpoAlvo;
    static readonly HashSet<byte> meusMortos = new();

    static void Fugir(Vector2 pos)
    {
        Vontade = "nao vi nada...";
        acao = Acao.Passear;
        destino = pos + Random.insideUnitCircle.normalized * 8f;
        task = null;
        fimVontade = Time.time + 6;
    }

    static void Atacar(PlayerControl eu, Vector2 pos)
    {
        // Barulhento: ela ouve de qualquer lugar. Os outros corpos, so se ver
        foreach (var p in PlayerControl.AllPlayerControls)
            if (p.Data != null && !p.Data.IsDead && p.Data.Role != null && p.Data.Role.Role == RoleTypes.Noisemaker)
                barulhentos.Add(p.PlayerId);

        var corpos = Time.time > proxCorpo ? Object.FindObjectsOfType<DeadBody>() : null;
        if (corpos != null) proxCorpo = Time.time + 0.3f;
        if (corpos != null) foreach (var corpo in corpos)
        {
            byte id = corpo.ParentId;
            if (meusMortos.Contains(id)) continue; // nunca reporta quem ela matou
            Vector2 onde = corpo.TruePosition;
            float distancia = Vector2.Distance(pos, onde);
            bool barulho = barulhentos.Contains(id);
            bool ve = distancia < ShipStatus.Instance.CalculateLightRadius(eu.Data)
                      && !PhysicsHelpers.AnythingBetween(pos, onde, Constants.ShadowMask, false);

            // Chegou no corpo que estava indo ver
            if (acao == Acao.IrCorpo && id == corpoAlvo && distancia < 1.5f)
            {
                acao = Acao.Passear;
                if (!impostora || R(0, 1) < 0.15f)
                {
                    Vontade = "ACHEI UM CORPO";
                    eu.CmdReportDeadBody(GameData.Instance.GetPlayerById(id));
                    return;
                }
                Fugir(pos);
                continue;
            }
            if ((!barulho && !ve) || !corposVistos.Add(id)) continue;

            Medo = impostora ? 40 : 90;
            // Impostora so chega perto se for barulhento, senao finge que nao viu
            if (impostora && !barulho) { Fugir(pos); continue; }
            acao = Acao.IrCorpo;
            corpoAlvo = id;
            destino = onde;
            task = null;
            fimVontade = Time.time + 30;
            Vontade = barulho ? "OUVI UM BARULHENTO" : "aquilo e um corpo??";
        }
        Carimbar(eu, pos);
        if (!Plugin.Matar.Value || eu.Data.Role == null || !eu.Data.Role.IsImpostor || eu.killTimer > 0 || Time.time < proxMatar) return;
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == eu || p.Data == null || p.Data.IsDead || p.inVent || p.Data.Role == null || p.Data.Role.IsImpostor) continue;
            if (Vector2.Distance(pos, p.transform.position) > 1.2f) continue;
            if (R(0, 1) < 0.02f + maldade * 0.04f + (p.PlayerId == Rival ? (fobia == "banana" ? 0.6f : ciano ? 0.3f : 0.1f) : 0))
            {
                Vontade = "PEGUEI " + p.Data.PlayerName;
                proxMatar = Time.time + Recarga();
                eu.CmdCheckMurder(p);
                meusMortos.Add(p.PlayerId);
                // foge depois de matar
                acao = Acao.Passear;
                task = null; fimVontade = Time.time + 5;
                alvo = p.PlayerId;
                destino = pos + Random.insideUnitCircle.normalized * 10f;
                return;
            }
        }
    }

    static SystemConsole AcharBotao()
    {
        foreach (var c in Object.FindObjectsOfType<SystemConsole>())
            if (c.MinigamePrefab != null && c.MinigamePrefab.TryCast<EmergencyMinigame>() != null) return c;
        return null;
    }

    static Vent DutoPerto(Vector2 pos)
    {
        var dutos = ShipStatus.Instance.AllVents;
        var perto = dutos[0];
        foreach (var v in dutos)
            if (Vector2.Distance(pos, v.transform.position) < Vector2.Distance(pos, perto.transform.position)) perto = v;
        return perto;
    }

    static Vent dutoAtual;

    static void Entrar(PlayerControl eu)
    {
        dutoAtual = DutoPerto(eu.GetTruePosition());
        Vontade = "sumi no duto";
        acao = Acao.Passear;
        Direcao = Vector2.zero;
        eu.NetTransform.RpcSnapTo(dutoAtual.transform.position);
        eu.MyPhysics.RpcEnterVent(dutoAtual.Id);
        sairDuto = Time.time + R(2, 5);
    }

    static void Duto(PlayerControl eu)
    {
        if (sairDuto == 0 || dutoAtual == null || Time.time < sairDuto) return;
        // Sai por um duto ligado a esse, igual no jogo
        var saidas = new List<Vent> { dutoAtual };
        if (dutoAtual.Left != null) saidas.Add(dutoAtual.Left);
        if (dutoAtual.Right != null) saidas.Add(dutoAtual.Right);
        if (dutoAtual.Center != null) saidas.Add(dutoAtual.Center);
        var v = saidas[Random.Range(0, saidas.Count)];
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
            // Aviso pra rixa no chat da reuniao
            if (!eu.Data.IsDead && Rival != 255 && Vivo(Rival) != null && (ciano || Raiva >= 60))
                eu.RpcSendChat(ciano ? fobia.ToUpperInvariant() + " NAO. VOTEM NO " + Nome(Rival).ToUpperInvariant()
                    : carimbado == Rival ? "Carimbei " + Nome(Rival) + " como SUS"
                    : "Vou Te Matar " + Nome(Rival));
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
        else if (!impostora && carimbado != 255 && Vivo(carimbado) != null) voto = carimbado;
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
            if (ciano && Vivo(Rival) != null) voto = Rival; // ciano primeiro
        if (voto == 255) voto = 253;
        }

        Vontade = voto == 253 ? "pulei o voto" : "votei em " + Nome(voto);
        tela.CmdCastVote(eu.PlayerId, voto);
    }

    // Nomes das cores na ordem do jogo
    static readonly string[] Cores = { "vermelho", "azul", "verde", "rosa", "laranja", "amarelo", "preto",
        "branco", "roxo", "marrom", "ciano", "lima", "vinho", "rose", "banana", "cinza", "bege", "coral" };
    static readonly string[] Acusa = { "sus", "foi", "matou", "vota", "impostor", "mentiu", "dutou", "kick", "burro", "noob", "imp", "matando", "mata", "chato", "ruim" };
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
        if (chamouReuniao && !impostora && !eu.Data.IsDead) Memoria.Avisar(eu, t);
        if (chamouReuniao && quem.Data != null && !quem.Data.IsDead) ContarChat(eu, t);
        int cor = eu.Data.DefaultOutfit.ColorId;
        bool sobreMim = t.Contains(eu.Data.PlayerName.ToLowerInvariant())
                        || (cor >= 0 && cor < Cores.Length && t.Contains(Cores[cor]));
        bool chavinho = t.Contains("chavinho");
        if (!sobreMim && !chavinho) return;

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
        // Chamaram de "chavinho" sem ser coisa ruim: nao conta
        if (!sobreMim && !acusou && !amigavel) return;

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
        Rancor[id] = r + (acusou ? 5 : 1);
        if (Rival == 255 || !Rancor.ContainsKey(Rival) || Rancor[id] > Rancor[Rival]) Rival = id;
        Raiva = Mathf.Clamp(Raiva + (acusou ? 45 : 8), 0, 100);
        Resumo = quem.Data.PlayerName + (acusou ? " me acusou" : " falou de mim");
    }
}
