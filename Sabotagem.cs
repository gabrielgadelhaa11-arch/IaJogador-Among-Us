using UnityEngine;

namespace IaJogadora;

// Inocente larga tudo pra consertar; impostora sabota de vez em quando
static class Sabotagem
{
    static float proximaSabotagem, mexerEm;

    public static void Nova() => proximaSabotagem = Time.time + Random.Range(25f, 50f);

    public static PlayerTask Atual(PlayerControl eu)
    {
        for (int i = 0; i < eu.myTasks.Count; i++)
        {
            var t = eu.myTasks[i];
            if (t == null || t.IsComplete) continue;
            var tipo = t.TaskType;
            if (tipo == TaskTypes.FixLights || tipo == TaskTypes.FixComms || tipo == TaskTypes.ResetReactor
                || tipo == TaskTypes.RestoreOxy || tipo == TaskTypes.ResetSeismic
                || tipo == TaskTypes.StopCharles) return t;
        }
        return null;
    }

    public static void Causar()
    {
        if (Time.time < proximaSabotagem) return;
        proximaSabotagem = Time.time + Random.Range(40f, 80f);
        var sistema = Random.value < 0.5f ? SystemTypes.Electrical : SystemTypes.Comms;
        ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Sabotage, (byte)sistema);
        Cerebro.Vontade = "SABOTEI kkkk";
    }

    public static void Resolver(PlayerControl eu, PlayerTask t)
    {
        Vector2 pos = eu.GetTruePosition();
        var locais = t.Locations;
        if (locais == null || locais.Count == 0) return;
        int perto = 0;
        for (int i = 1; i < locais.Count; i++)
            if (Vector2.Distance(pos, locais[i]) < Vector2.Distance(pos, locais[perto])) perto = i;

        Cerebro.Vontade = "SABOTAGEM! vou consertar";
        Vector2 painel = locais[perto];
        Vector2 frente = painel + Vector2.down * 0.6f;
        if (!Caminho.PontoLivre(frente)) frente = painel;
        if (Vector2.Distance(pos, frente) > 0.9f || pos.y > painel.y + 0.2f)
        {
            Cerebro.Direcao = Caminho.Direcao(pos, frente);
            mexerEm = Time.time + 1.5f;
            return;
        }
        Cerebro.Direcao = Vector2.zero;
        if (Time.time < mexerEm) return;
        mexerEm = Time.time + 1f;

        var nave = ShipStatus.Instance;
        byte segurar = (byte)(64 | perto);
        switch (t.TaskType)
        {
            case TaskTypes.FixLights:
                var luz = nave.Systems[SystemTypes.Electrical].TryCast<SwitchSystem>();
                if (luz == null) return;
                for (int i = 0; i < 5; i++)
                {
                    if ((luz.ActualSwitches & (1 << i)) == (luz.ExpectedSwitches & (1 << i))) continue;
                    nave.RpcUpdateSystem(SystemTypes.Electrical, (byte)i);
                    return;
                }
                break;
            case TaskTypes.FixComms:
                nave.RpcUpdateSystem(SystemTypes.Comms, 0);
                nave.RpcUpdateSystem(SystemTypes.Comms, segurar);
                nave.RpcUpdateSystem(SystemTypes.Comms, (byte)(16 | perto));
                break;
            case TaskTypes.ResetReactor: nave.RpcUpdateSystem(SystemTypes.Reactor, segurar); break;
            case TaskTypes.RestoreOxy: nave.RpcUpdateSystem(SystemTypes.LifeSupp, segurar); break;
            case TaskTypes.ResetSeismic: nave.RpcUpdateSystem(SystemTypes.Laboratory, segurar); break;
        }
    }
}
