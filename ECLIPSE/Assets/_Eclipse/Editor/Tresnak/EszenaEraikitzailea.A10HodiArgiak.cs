using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A10.4 D2 (27/11, Ion-ek ikertzeko eta zuzentzeko baimena): pasilloetako hodi-argiak. Kit-eko Profile1 piezak "Point Light" bat du bere
    /// erdian (pieza-espazioko (0,0,0)): zorutik 1,16 m, pasilloaren erdian, HypJo-ren bularraren altueran. Pertsonaiak argiaren barrutik
    /// pasatzen dira eta distira ikaragarriak sortzen dira (Play-n neurtua, M3 J1_Erreaktorea: bularra 189, korrika 363, jauzia 3286,
    /// makurtuta kaskoa 134; ingurunea ~0,2).
    /// Aldaera lehenetsia (neurtua): erdian, zorutik 2,10 m, intentsitatea ×1,4. HypJo: bularra ≤ 1,3, kaskoa ≤ 4,6 (jauzian ~13);
    /// zorua −15 %, horma baxua −29 %, horma garaia +62 %, sabaian gune distiratsua (max ≈ 4,5).
    /// Aurrebista lehenetsita; aplikatu: Undo talde bakarrean (batch-ean gorde; Editorean ez). Idenpotentea: kokapena da markatzailea
    /// (helburuan badago, ez da intentsitatea berriz biderkatzen). Intentsitatea erlatiboki biderkatzen da (A10.3-ko larrialdi-argiak mantentzen dira).
    /// Lehengoratzea: -eclipseA10HodiJatorrizkoa (edo Editorean jatorrizkoa = true).
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private const string A10HodiMarka = "ECL_A10HODIARGIAK";
        private const float A10HodiAltueraLehenetsia = 2.10f;
        private const float A10HodiFaktoreLehenetsia = 1.4f;

        [MenuItem("ECLIPSE/A10/Hodi-argiak/Aurrebista (eszena irekia)")]
        private static void A10HodiAurrebistaMenua() => Debug.Log(A10HodiIrekian(false, false));

        [MenuItem("ECLIPSE/A10/Hodi-argiak/Aplikatu (eszena irekia, gorde gabe)")]
        private static void A10HodiAplikatuMenua() => Debug.Log(A10HodiIrekian(true, false));

        [MenuItem("ECLIPSE/A10/Hodi-argiak/Lehengoratu jatorrizkora (eszena irekia, gorde gabe)")]
        private static void A10HodiLehengoratuMenua() => Debug.Log(A10HodiIrekian(true, true));

        private static string A10HodiIrekian(bool aplikatu, bool jatorrizkoa)
        {
            Scene eszena = SceneManager.GetActiveScene();
            foreach (KeyValuePair<string, Func<MailaDef>> m in Mailak)
            {
                if (eszena.name == m.Value().Izena)
                {
                    return A10HodiArgiakEditorean(m.Key, aplikatu, System.IO.Path.GetDirectoryName(eszena.path)?.Replace('\\', '/') + "/", jatorrizkoa);
                }
            }

            return $"{A10HodiMarka}_ERROR ireki misio bat (Mision01/02/03)";
        }

        /// <summary>Batchmode: -eclipseMaila 1|2|3 [-eclipseKarpeta ...] [-eclipseAplikatu] [-eclipseA10HodiJatorrizkoa] [-eclipseA10HodiAltuera 2.10] [-eclipseA10HodiFaktorea 1.4].</summary>
        public static void BatchA10HodiArgiak()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                string[] arg = Environment.GetCommandLineArgs();
                bool aplikatu = arg.Contains("-eclipseAplikatu");
                bool jatorrizkoa = arg.Contains("-eclipseA10HodiJatorrizkoa");
                float altuera = float.Parse(A10Argumentua("-eclipseA10HodiAltuera", A10HodiAltueraLehenetsia.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
                float faktorea = float.Parse(A10Argumentua("-eclipseA10HodiFaktorea", A10HodiFaktoreLehenetsia.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                A10HodiArgiakExekutatu(d, eszena, aplikatu, jatorrizkoa, altuera, faktorea, out int aldaketak, out bool ondo);
                if (ondo && aplikatu && aldaketak > 0 && !EditorSceneManager.SaveScene(eszena))
                {
                    throw new InvalidOperationException("Eszena ezin izan da gorde.");
                }

                kodea = ondo ? 0 : 1;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{A10HodiMarka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        /// <summary>Editore irekian, eszena aktiboan, gorde GABE.</summary>
        public static string A10HodiArgiakEditorean(string maila, bool aplikatu, string karpeta = "", bool jatorrizkoa = false,
            float altuera = A10HodiAltueraLehenetsia, float faktorea = A10HodiFaktoreLehenetsia)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return $"{A10HodiMarka}_ERROR Play moduan ezin da exekutatu";
            }

            if (!Mailak.TryGetValue(maila, out Func<MailaDef> sortzailea))
            {
                return $"{A10HodiMarka}_ERROR maila ezezaguna: {maila}";
            }

            MailaDef d = sortzailea();
            if (!string.IsNullOrEmpty(karpeta))
            {
                d.Karpeta = karpeta.TrimEnd('/') + "/";
            }

            Scene eszena = SceneManager.GetActiveScene();
            return eszena.path != d.Bidea
                ? $"{A10HodiMarka}_ERROR eszena aktiboa {eszena.path} da; ireki {d.Bidea}"
                : A10HodiArgiakExekutatu(d, eszena, aplikatu, jatorrizkoa, altuera, faktorea, out _, out _);
        }

        private static string A10HodiArgiakExekutatu(MailaDef d, Scene eszena, bool aplikatu, bool jatorrizkoa, float altuera, float faktorea, out int aldaketak, out bool ondo)
        {
            aldaketak = 0;
            ondo = false;
            string modua = jatorrizkoa ? "lehengoratu" : $"erdian {altuera:0.00} m, ×{faktorea:0.00}";
            var informea = new Informea(Tresna, A10HodiMarka, $"{d.Izena}: hodi-argiak A10.4 ({modua}; {(aplikatu ? "aplikatu" : "aurrebista")})", d.Bidea, d.Erroa);
            GameObject erroa = eszena.GetRootGameObjects().FirstOrDefault(o => o.name == d.Erroa);
            if (erroa == null || faktorea <= 0f || altuera < 1.5f || altuera > 2.6f)
            {
                informea.AmaituErrorearekin(erroa == null ? $"{d.Erroa} ez dago eszenan" : "parametro baliogabeak (altuera 1,5–2,6 m, faktorea > 0)");
                return $"{A10HodiMarka}_ERROR parametroak edo erroa";
            }

            Physics.SyncTransforms();
            var aldatzeko = new List<(Light Argia, Vector3 Kokapena, float Intentsitatea, string Pasilloa)>();
            var lerroak = new List<string>();
            int ondoDaude = 0, ezohikoak = 0, piztuta = 0, guztira = 0;
            foreach (Light argia in erroa.GetComponentsInChildren<Light>(true))
            {
                Transform t = argia.transform;
                Transform pieza = t.parent;
                if (argia.type != LightType.Point || t.name != "Point Light" || pieza == null || !pieza.name.StartsWith("Profile1__", StringComparison.Ordinal)
                    || pieza.parent == null || pieza.parent.name != "Hodia" || pieza.parent.parent == null || !pieza.parent.parent.name.StartsWith(PasilloAurrizkia, StringComparison.Ordinal))
                {
                    continue;
                }

                guztira++;
                if (argia.enabled)
                {
                    piztuta++;
                }

                string pasilloa = pieza.parent.parent.name;
                if (!A10ZoruaPiezarenAzpian(pieza.position, out float zorua))
                {
                    ezohikoak++;
                    lerroak.Add($"{pasilloa}/{pieza.name}: zorurik ez azpian; saltatuta");
                    continue;
                }

                Vector3 helburua = pieza.InverseTransformPoint(new Vector3(pieza.position.x, zorua + altuera, pieza.position.z));
                bool jatorrian = t.localPosition.sqrMagnitude < 1e-6f;
                bool helburuan = (t.localPosition - helburua).sqrMagnitude < 1e-6f;
                if (jatorrizkoa ? jatorrian : helburuan)
                {
                    ondoDaude++;
                    continue;
                }

                if (jatorrizkoa ? !helburuan : !jatorrian)
                {
                    ezohikoak++;
                    lerroak.Add($"{pasilloa}/{pieza.name}: kokapen ezezaguna {t.localPosition}; ez da ukitzen");
                    continue;
                }

                aldatzeko.Add(jatorrizkoa
                    ? (argia, Vector3.zero, argia.intensity / faktorea, pasilloa)
                    : (argia, helburua, argia.intensity * faktorea, pasilloa));
            }

            aldaketak = aldatzeko.Count;
            informea.Lerroa($"- **Hodi-argiak:** {guztira} ({piztuta} piztuta); aldatzeko {aldaketak}; ondo daudenak {ondoDaude}; ezohikoak {ezohikoak}");
            informea.Atala("Pasilloak (aldatzeko argiak)", aldatzeko.GroupBy(a => a.Pasilloa).Select(g =>
                $"{g.Key}: {g.Count()} argi ({g.Count(a => a.Argia.enabled)} piztuta); intentsitatea {g.First().Argia.intensity:0.00} → {g.First().Intentsitatea:0.00}").ToList());
            informea.Atala("Oharrak", lerroak);
            string laburpena = $"{d.Izena}: {guztira} hodi-argi ({piztuta} piztuta), {aldaketak} aldatzeko, {ondoDaude} ondo, {ezohikoak} ezohiko ({modua})";
            if (!aplikatu || aldaketak == 0)
            {
                informea.AmaituOndo(aplikatu ? "0 aldaketa (idenpotentea)" : $"aurrebista: {aldaketak} aldaketa");
                ondo = true;
                return $"{A10HodiMarka}_{(aplikatu ? "OK" : "AURREBISTA")} {laburpena}";
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName($"A10.4 hodi-argiak {d.Izena}");
            int taldea = Undo.GetCurrentGroup();
            foreach ((Light argia, Vector3 kokapena, float intentsitatea, string _) in aldatzeko)
            {
                Undo.RecordObject(argia.transform, "A10.4 hodi-argia");
                Undo.RecordObject(argia, "A10.4 hodi-argia");
                argia.transform.localPosition = kokapena;
                argia.intensity = intentsitatea;
                if (PrefabUtility.IsPartOfPrefabInstance(argia.gameObject))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(argia.transform);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(argia);
                }
            }

            Undo.CollapseUndoOperations(taldea);
            informea.AmaituOndo($"{aldaketak} aldaketa aplikatuta{(Application.isBatchMode ? string.Empty : " (Editorean: eszena ez da gorde)")}");
            ondo = true;
            return $"{A10HodiMarka}_OK {laburpena}: aplikatuta";
        }

        /// <summary>Piezaren pibotaren azpiko zorua (kolisioak, A10.2-ko kamera-kolisioak kanpo), 3 m-ra arte.</summary>
        private static bool A10ZoruaPiezarenAzpian(Vector3 p, out float zorua)
        {
            foreach (RaycastHit jo in Physics.RaycastAll(p, Vector3.down, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(j => j.distance))
            {
                if (!(jo.collider is MeshCollider mk && A10KameraKolisioaDa(mk)))
                {
                    zorua = jo.point.y;
                    return true;
                }
            }

            zorua = 0f;
            return false;
        }
    }
}
