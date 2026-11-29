using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A12.6: misio bakoitzeko etsai-banaketa (MisioEdukia: _etsaiAurrefab eta _etsaiKopurua), Ion-en progresioaren arabera:
    /// M1 lehen infektatuak (2, lasaitasuna eta elkarrizketak mantenduz); M2 infektatua + azkarra + soldadu ustela (5 markatzaileak, soldadu aliatuekin; tentsio handiagoa);
    /// M3 Creep nagusi (6 markatzailetik 4) + azkarra + soldadu ustela. Eszenak ez dira ukitzen (Resources/Misioak/ME_* bakarrik).
    /// A12.12: progresio bisuala: M1 infektatu berriak; M2 berriak eta aurreratuak; M3 aurreratuak (familia-kopuruak eta profilak berdin).
    /// Aurrebista lehenetsia; idenpotentea; informea docs/qa/tresnak-en; marka ECL_MISIOETSAIAK_OK.
    /// </summary>
    public static class MisioEtsaiakTresna
    {
        private const string Tresna = "MisioEtsaiakTresna";
        private const string Marka = "ECL_MISIOETSAIAK";

        internal static readonly (string Asset, string Aurrefabak, int Kopurua)[] Banaketa =
        {
            ("Assets/Resources/Misioak/ME_Mision01_Laborategia.asset", "Borroka/PF_Etsaia_Infektatua", 2),
            // M2: 5 markatzaileak (A12.8: sorgailuen aretoan borroka bateratua soldadu aliatuekin). A12.12: 4. eta 5. markatzaileak infekzio
            // aurreratukoak (lehen: infektatua eta azkarra; familia-kopuru berak: 2 infektatu, 2 azkar, soldadu ustel 1).
            ("Assets/Resources/Misioak/ME_Mision02_Energia.asset",
                "Borroka/PF_Etsaia_Infektatua;Borroka/PF_Etsaia_Azkarra;Borroka/PF_Etsaia_SoldaduUstela;Borroka/PF_Etsaia_Infektatua_Aurreratua;Borroka/PF_Etsaia_Azkarra_Aurreratua", -1),
            // M3 (erreaktorea, esperimentuaren bihotza): azkarra infekzio aurreratukoa (A12.12).
            ("Assets/Resources/Misioak/ME_Mision03_Erreaktorea.asset",
                "Borroka/PF_Munstroa_Creep;Borroka/PF_Etsaia_Azkarra_Aurreratua;Borroka/PF_Munstroa_Creep_Azkarra;Borroka/PF_Etsaia_SoldaduUstela;Borroka/PF_Munstroa_Creep_Bortitza", -1),
        };

        [MenuItem("ECLIPSE/Misioak/Etsai-banaketa (A12): aurrebista")]
        private static void MenuAurrebista() => Editorean(false);

        [MenuItem("ECLIPSE/Misioak/Etsai-banaketa (A12): aplikatu")]
        private static void MenuAplikatu()
        {
            if (EditorUtility.DisplayDialog(Tresna, "Misioetako etsai-banaketa aldatu (ME_* aktiboak; eszenak ez)?", "Aplikatu", "Utzi"))
            {
                Editorean(true);
            }
        }

        public static string Editorean(bool aplikatu)
        {
            var aldaketak = new List<string>();
            var egiaztapenak = new List<string>();
            var informea = new Informea(Tresna, Marka, aplikatu ? "Aplikatu" : "Aurrebista", "Resources/Misioak/ME_*", "Etsai-banaketa (A12.6)");
            try
            {
                foreach ((string asset, string aurrefabak, int kopurua) in Banaketa)
                {
                    foreach (string b in aurrefabak.Split(';'))
                    {
                        if (Resources.Load<GameObject>(b) == null)
                        {
                            throw new InvalidOperationException($"Ez dago Resources/{b}");
                        }
                    }

                    var o = AssetDatabase.LoadAssetAtPath<ScriptableObject>(asset) ?? throw new InvalidOperationException($"Ez dago {asset}");
                    var so = new SerializedObject(o);
                    SerializedProperty a = so.FindProperty("_etsaiAurrefab"), k = so.FindProperty("_etsaiKopurua");
                    if (a.stringValue == aurrefabak && k.intValue == kopurua)
                    {
                        egiaztapenak.Add($"{asset}: zuzena ({kopurua}; {aurrefabak})");
                        continue;
                    }

                    aldaketak.Add($"{asset}: '{a.stringValue}' ({k.intValue}) → '{aurrefabak}' ({kopurua})");
                    if (aplikatu)
                    {
                        Undo.RecordObject(o, Tresna);
                        a.stringValue = aurrefabak;
                        k.intValue = kopurua;
                        so.ApplyModifiedProperties();
                        EditorUtility.SetDirty(o);
                    }
                }

                if (aplikatu)
                {
                    AssetDatabase.SaveAssets();
                }

                informea.Atala(aplikatu ? "Aplikatutako aldaketak" : "Aplikatuko liratekeen aldaketak", aldaketak);
                informea.Atala("Egiaztapenak", egiaztapenak);
                informea.AmaituOndo($"{aldaketak.Count} aldaketa");
                return $"{Marka}_OK {aldaketak.Count} aldaketa\n" + string.Join("\n", aldaketak.Concat(egiaztapenak));
            }
            catch (Exception salbuespena)
            {
                informea.AmaituErrorearekin(salbuespena.ToString());
                return $"{Marka}_ERROR {salbuespena.Message}";
            }
        }
    }
}
