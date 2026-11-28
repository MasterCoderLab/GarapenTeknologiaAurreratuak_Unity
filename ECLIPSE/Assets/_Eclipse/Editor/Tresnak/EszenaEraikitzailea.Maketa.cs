using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A5: misio edo prototipo baten "maketa" esportatu (irakurketa hutsa; eszena ez da gordetzen), Blender-en bolumen-errendatzeko
    /// (a2_blender/scripts/a5_maketa.py). Geure tresnak sortutako datuak bakarrik: kolisio-kutxak (gela bakoitzaren sabaia markatuta),
    /// gelen bolumenak, beira propioak (PF_Beira*), argiak eta misioaren kamerak. Kit-en mallak EZ dira esportatzen (Asset Store-ko
    /// EULA): maketa geometria propioa da, eta Claude-k ikus dezake. Erabilera: -eclipseMaila 1|2|3|1p -eclipseIrteera &lt;fitxategia.json&gt;.
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private const string MkMarka = "ECL_MAKETA";

        public static void BatchMaketaEsportatu()
        {
            int kodea = 1;
            try
            {
                MailaDef d = BatchMailaLortu();
                string[] args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-eclipseIrteera");
                string irteera = i >= 0 && i + 1 < args.Length ? args[i + 1] : throw new ArgumentException("-eclipseIrteera <fitxategia.json> falta da");
                if (File.Exists(irteera))
                {
                    throw new IOException($"Badago {irteera}: ez da gainidazten");
                }

                Scene eszena = EditorSceneManager.OpenScene(d.Bidea, OpenSceneMode.Single);
                GameObject erroa = eszena.GetRootGameObjects().First(o => o.name == d.Erroa);
                string json = MaketaJson(d, erroa, out string laburpena);
                File.WriteAllText(irteera, json);
                Debug.Log($"{MkMarka}_OK {d.Izena}: {laburpena} → {irteera}");
                kodea = 0;
            }
            catch (Exception salbuespena)
            {
                Debug.LogError($"{MkMarka}_ERROR {salbuespena}");
            }

            EditorApplication.Exit(kodea);
        }

        private static string MaketaJson(MailaDef d, GameObject erroa, out string laburpena)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            string V(Vector3 v) => string.Format(ci, "[{0:0.###},{1:0.###},{2:0.###}]", v.x, v.y, v.z);
            string K(Color c) => string.Format(ci, "[{0:0.###},{1:0.###},{2:0.###}]", c.r, c.g, c.b);
            var sb = new StringBuilder();
            sb.Append("{\"izena\":\"").Append(d.Izena).Append("\",");

            // Gelak (trigger-ak): bolumenak eta sabaiaren altuera.
            BoxCollider[] gelak = erroa.GetComponentsInChildren<BoxCollider>(true).Where(k => k.isTrigger && k.name.StartsWith("Gela_", StringComparison.Ordinal)).ToArray();
            var sabaiak = new Dictionary<string, float>();
            sb.Append("\"gelak\":[");
            sb.Append(string.Join(",", gelak.Select(g =>
            {
                string izena = g.name.Substring(5);
                string sala = izena.StartsWith("C_", StringComparison.Ordinal) ? izena.Substring(2) : izena;
                sabaiak[sala] = g.bounds.max.y;
                return $"{{\"izena\":\"{izena}\",\"c\":{V(g.bounds.center)},\"s\":{V(g.bounds.size)}}}";
            })));
            sb.Append("],");

            // Kolisio-kutxak: Geometria/<sala>/Kolisioak/Kolisioa__NNN. Sabaia: gelaren goiko ertzean dagoen xafla horizontala.
            int kutxak = 0, sabaiKop = 0;
            sb.Append("\"kutxak\":[");
            var lerroak = new List<string>();
            foreach (BoxCollider k in erroa.GetComponentsInChildren<BoxCollider>(true).Where(k => !k.isTrigger && k.transform.parent != null && k.transform.parent.name == Kolisioak))
            {
                string sala = k.transform.parent.parent != null ? k.transform.parent.parent.name : string.Empty;
                Bounds b = k.bounds;
                bool horizontala = b.size.y < 0.45f && b.size.x > 0.9f && b.size.z > 0.9f;
                bool sabaia = horizontala && sabaiak.TryGetValue(sala, out float goia) && Mathf.Abs(b.min.y - goia) < 0.25f;
                string mota = sabaia ? "sabaia" : horizontala && b.max.y < 0.05f ? "zorua" : horizontala ? "plataforma" : b.size.y > 2.2f ? "horma" : "oztopoa";
                sabaiKop += sabaia ? 1 : 0;
                kutxak++;
                lerroak.Add($"{{\"sala\":\"{sala}\",\"mota\":\"{mota}\",\"c\":{V(b.center)},\"s\":{V(b.size)}}}");
            }

            sb.Append(string.Join(",", lerroak)).Append("],");

            // Beira propioak (PF_Beira, PF_Beira_Zilindroa): bolumen gardenak.
            Renderer[] beirak = erroa.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("PF_Beira", StringComparison.Ordinal)).ToArray();
            sb.Append("\"beirak\":[").Append(string.Join(",", beirak.Select(r => $"{{\"c\":{V(r.bounds.center)},\"s\":{V(r.bounds.size)},\"zilindroa\":{(r.name.Contains("Zilindroa") ? "true" : "false")}}}"))).Append("],");

            // Argiak (sortutakoak): mota, kolorea, intentsitatea, tartea.
            Light[] argiak = erroa.GetComponentsInChildren<Light>(true).Where(a => a.type == LightType.Point || a.type == LightType.Spot).ToArray();
            sb.Append("\"argiak\":[").Append(string.Join(",", argiak.Select(a =>
                string.Format(ci, "{{\"p\":{0},\"kolorea\":{1},\"intentsitatea\":{2:0.##},\"tartea\":{3:0.##},\"piztuta\":{4}}}", V(a.transform.position), K(a.color), a.intensity, a.range, a.enabled ? "true" : "false")))).Append("],");

            // Misioaren kamerak (ion_* kapturen ikuspegi berak) eta spawn-a.
            sb.Append("\"kamerak\":[").Append(string.Join(",", MailaKamerak(d).Select(k => $"{{\"izena\":\"{k.Izena}\",\"begia\":{V(k.Begia)},\"helburua\":{V(k.Helburua)}}}"))).Append("]}");
            laburpena = $"{gelak.Length} gela, {kutxak} kutxa ({sabaiKop} sabai), {beirak.Length} beira, {argiak.Length} argi";
            return sb.ToString();
        }
    }
}
