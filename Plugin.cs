using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace IaJogadora;

[BepInPlugin("ia.jogadora", "IaJogadora", "0.1.0")]
public class Plugin : BasePlugin
{
    public static ConfigEntry<bool> Assombrar, AssombracaoTeste, Ligada, Dutar, Botao, Matar, Possuir;
    public static BepInEx.Logging.ManualLogSource Registro;

    public override void Load()
    {
        Registro = Log;
        Assombrar = Config.Bind("IA", "Assombrar", true, "Assombracao clonada (so como host)");
        AssombracaoTeste = Config.Bind("IA", "AssombracaoTeste", true, "Repete a cada 25s pra testar");
        Possuir = Config.Bind("IA", "Possuir", true, "Puxa a rixa por 1s (so como host)");
        Ligada = Config.Bind("IA", "Ligada", true, "Liga a IA");
        Dutar = Config.Bind("IA", "Dutar", true, "Duta mesmo sem ser engenheiro");
        Botao = Config.Bind("IA", "Botao", true, "Aperta o botao de qualquer lugar");
        Matar = Config.Bind("IA", "Matar", true, "Mata quando for impostor");
        new Harmony("ia.jogadora").PatchAll();
        Log.LogInfo("IaJogadora carregada");
    }
}
