using System.Collections.Generic;
using System.Linq;
using Eclipse.Misioak;
using UnityEngine;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A5: misioen birdiseinuaren prototipo isolatuak (Eszenak/Proba/). Misio behin betikoak ez dira ukitzen.
    /// M1 prototipoa, "atrio zientifikoa": laborategi nagusi handia (8×6 gelaxka, 7,5 m), kontentzio-ganbera beirazkoa erdian,
    /// solairuartea eskailerarekin, eta laborategiak, zerbitzariak, kontrola eta koarentena atrioari ATXIKITA (irekidurak eta
    /// beirateak, hodirik gabe). 4 pasillo bakarrik (23 ziren): bizkarrezurra sarreran, zerbitzu-bide iluna eta irteerako blokeoa.
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private static MailaDef Mision01Prototipoa()
        {
            Color zuria = new Color(0.82f, 0.92f, 1f);
            Color urdina = new Color(0.35f, 0.62f, 1f);
            Color ziana = new Color(0.3f, 0.85f, 1f);
            Color iluna = new Color(0.25f, 0.4f, 0.8f);
            Color gorria = new Color(1f, 0.15f, 0.1f);
            const string Atrioa = "LabNagusia";
            const float Solairua = 3.6f;
            const float AteAltuera = 3.2f;

            var ap = new List<MailaApaingarri>();
            // Atrioa: probetak kontentzio-ganberaren bi aldeetan; ganberan, bi lagin.
            foreach (float z in new[] { 9.5f, 10.5f })
            {
                ap.AddRange(Probeta(Atrioa, 10f, z));
                ap.AddRange(Probeta(Atrioa, 14f, z));
            }

            // Kontentzio-ganberaren erdian: espezimen-tanke handia (3 m-ko oina, 4 m-ko beira).
            ap.Add(A(Atrioa, "PF_Oina", 12f, 0.25f, 10f, 0f, 3f, 0.5f, 3f, true));
            ap.Add(A(Atrioa, "PF_Nukleoa", 12f, 2.3f, 10f, 0f, 0.9f, 3.4f, 0.9f));
            ap.Add(A(Atrioa, "PF_Beira_Zilindroa", 12f, 2.55f, 10f, 0f, 2.6f, 4.1f, 2.6f, true));
            ap.Add(A(Atrioa, "PF_Oina", 12f, 4.75f, 10f, 0f, 3f, 0.4f, 3f));
            // Egitura: altzairuzko habeak sabaian (paneletako lerroen artean) eta zutabeak hormetan (leihoen artean).
            foreach (float x in new[] { 10f, 12f, 14f })
            {
                ap.Add(A(Atrioa, "PF_Zutabea", x, 7.2f, 9f, 0f, 0.45f, 0.55f, 22.4f));
            }

            foreach ((float x, float z) in new[] { (9f, 11.88f), (15f, 11.88f), (9f, 6.12f), (15f, 6.12f), (15.88f, 7f), (15.88f, 11f) })
            {
                ap.Add(A(Atrioa, "PF_Zutabea", x, 3.75f, z, 0f, 0.45f, 7.5f, 0.45f, true));
            }
            // Laborategiak: probetak hegoaldeko hormaren ondoan.
            foreach (float x in new[] { 9.5f, 10.5f, 11.3f })
            {
                ap.AddRange(Probeta("Biologia", x, 3.6f));
            }

            foreach (float x in new[] { 12.8f, 13.8f })
            {
                ap.AddRange(Probeta("Lab1", x, 3.6f));
            }

            // Zerbitzariak: datu-nukleoak.
            foreach (float x in new[] { 9.2f, 10.6f })
            {
                foreach (float z in new[] { 13.7f, 14.5f })
                {
                    ap.Add(A("Zerbitzariak", "PF_DatuNukleoa", x, 1.75f, z));
                }
            }

            // Pantailak.
            ap.Add(A(Atrioa, "PF_Pantaila_Urdina", 12f, 5.6f, 11.95f, 0f, 9f, 2.4f, 0.05f));
            ap.Add(A("Kontrola", "PF_Pantaila_Urdina", 14f, 3.2f, 14.95f, 0f, 7f, 1.8f, 0.05f));
            ap.Add(A("Harrera", "PF_Pantaila_Urdina", 6f, 2.6f, 9.95f, 0f, 3f, 1.2f, 0.05f));
            ap.Add(A("Esnatzea", "PF_Pantaila_Gorria", -2.95f, 2.4f, 8.5f, 0f, 0.05f, 0.8f, 2.4f));

            return new MailaDef
            {
                Izena = "08_M1_Prototipoa",
                Karpeta = EszenaKarpeta + "Proba/",
                Erroa = "Sektorea1",
                Aurrizkia = "M1P",
                Giroa = new Color(0.06f, 0.08f, 0.115f),
                LainoDentsitatea = 0.018f,
                LainoKolorea = new Color(0.04f, 0.06f, 0.09f),
                Gelak = new[]
                {
                    G("Esnatzea", -3, 7, 3, 3, "ESNATZEA", zuria, 3.5f, zoruKit: true),
                    G("Harrera", 4, 7, 4, 3, "HARRERA", urdina, 4f),
                    G(Atrioa, 8, 6, 8, 6, "LABNAGUSIA", zuria, 5.5f, ilarak: 3, panela: "PF_ArgiPanela_Ziana"),
                    G("Biologia", 8, 3, 4, 3, "BIOLOGIA", iluna, 2.4f),
                    G("Lab1", 12, 3, 4, 3, "LAB1", zuria, 4.5f),
                    G("Zerbitzariak", 8, 12, 4, 3, "ZERBITZARIAK", iluna, 3f, panela: "PF_ArgiPanela_Ziana"),
                    G("Kontrola", 12, 12, 4, 3, "KONTROLA", urdina, 5f),
                    G("Koarentena", 16, 7, 4, 4, "KOARENTENA", gorria, 3f, ilarak: 3, panela: "PF_ArgiPanela_Gorria", pultsua: true),
                    G("Biltegia", -3, 13, 5, 3, "BILTEGIA", urdina, 2.5f),
                    G("Irteera", 17, 14, 3, 3, "IRTEERA", ziana, 4f),
                },
                Loturak = new[]
                {
                    // Bizkarrezurra: mediku-gelatik segurtasun-kontrolera.
                    L("Esnatzea", E, 8, "Harrera", true, true, HodiArgia.Argitua, zuria),
                    // Zerbitzu-bide iluna (bigarren ibilbidea): biltegi hotzetik zerbitzarietara.
                    L("Esnatzea", I, -2, "Biltegia", true, true, HodiArgia.Iluna, gorria),
                    L("Biltegia", E, 13, "Zerbitzariak", true, true, HodiArgia.Iluna, iluna),
                    // Irteera, blokeoarekin.
                    L("Koarentena", I, 18, "Irteera", true, true, HodiArgia.Erdia, gorria, blokeoa: 2, seinaleaA: "ENERGIA"),
                },
                Irekidurak = new[]
                {
                    // Segurtasun-kontroletik atriora: bi gelaxkako atari handia, horma osoan (errebelazioa).
                    O("Harrera", E, 8), O("Harrera", E, 9),
                    // Atrioari atxikitako gelak: atebide zabalak (solairuartearen azpitik).
                    O(Atrioa, H, 8, AteAltuera), O(Atrioa, H, 15, AteAltuera),
                    O(Atrioa, I, 10, AteAltuera), O(Atrioa, I, 13, AteAltuera),
                    O(Atrioa, E, 8, AteAltuera),
                },
                Leihoak = new[]
                {
                    // Beirateak atriotik gela bakoitzera (bi aldeetan).
                    W(Atrioa, H, 9), W(Atrioa, H, 10), W(Atrioa, H, 11), W("Biologia", I, 9), W("Biologia", I, 10), W("Biologia", I, 11),
                    W(Atrioa, H, 12), W(Atrioa, H, 13), W(Atrioa, H, 14), W("Lab1", I, 12), W("Lab1", I, 13), W("Lab1", I, 14),
                    W(Atrioa, I, 8), W(Atrioa, I, 9), W(Atrioa, I, 11), W("Zerbitzariak", H, 8), W("Zerbitzariak", H, 9), W("Zerbitzariak", H, 11),
                    W(Atrioa, I, 12), W(Atrioa, I, 14), W(Atrioa, I, 15), W("Kontrola", H, 12), W("Kontrola", H, 14), W("Kontrola", H, 15),
                    W(Atrioa, E, 9), W(Atrioa, E, 10), W("Koarentena", M, 9), W("Koarentena", M, 10),
                    W("Biologia", E, 4), W("Lab1", M, 4),
                },
                BarneHormak = new[]
                {
                    // Kontentzio-ganbera beirazkoa (11..13 × 9..11), 5 m-ko beira. Ekialdeko iparraldeko panela falta da: kontentzioa hautsita.
                    HHb(Atrioa, 11, 9, 5f), HHb(Atrioa, 12, 9, 5f),
                    HHb(Atrioa, 11, 11, 5f), HHb(Atrioa, 12, 11, 5f),
                    HVb(Atrioa, 11, 9, 5f), HVb(Atrioa, 11, 10, 5f),
                    HVb(Atrioa, 13, 9, 5f),
                },
                Plataformak = new[]
                {
                    // Solairuartea: hegoaldeko pasabidea eta ekialdeko begiratokia; ganberaren sabaia.
                    Plat(Atrioa, 8f, 6f, 16f, 7.3f, Solairua),
                    Plat(Atrioa, 14.7f, 7.3f, 16f, 12f, Solairua),
                    Plat(Atrioa, 11f, 9f, 13f, 11f, 5.2f),
                },
                Barandak = new[]
                {
                    Bar(Atrioa, 8f, 7.3f, 9.68f, 7.3f, Solairua),
                    Bar(Atrioa, 10.32f, 7.3f, 14.7f, 7.3f, Solairua),
                    Bar(Atrioa, 14.7f, 7.3f, 14.7f, 12f, Solairua),
                },
                Eskailerak = new[]
                {
                    new MailaEskailera { Sala = Atrioa, X = 10f, Z = 7.3f, Alde = H, Y0 = 0f, Y1 = Solairua, Zabalera = 2.4f },
                },
                ArgiGehigarriak = new[]
                {
                    new MailaArgi { Izena = "Argia_Kontentzioa", X = 12f, Y = 3.4f, Z = 10f, Kolorea = gorria, Intentsitatea = 7f, Tartea = 10f, Pultsua = true },
                    new MailaArgi { Izena = "Argia_Probetak_M", X = 10f, Y = 3.3f, Z = 10f, Kolorea = ziana, Intentsitatea = 2.5f, Tartea = 5f },
                    new MailaArgi { Izena = "Argia_Probetak_E", X = 14f, Y = 3.3f, Z = 10f, Kolorea = ziana, Intentsitatea = 2.5f, Tartea = 5f },
                    new MailaArgi { Izena = "Argia_Solairuartea", X = 12f, Y = 5.6f, Z = 6.7f, Kolorea = ziana, Intentsitatea = 5f, Tartea = 14f },
                },
                Propak = new[]
                {
                    P("Esnatzea", "Container_small", -0.8f, -0.8f),
                    P("Esnatzea", "Box1", -0.8f, 0.85f, 0f, true),
                    P("Esnatzea", "Old_computer", 0.85f, -0.95f),
                    P("Harrera", "Rack", 0f, -0.85f),
                    P("Harrera", "Old_computer", -0.85f, -0.9f),
                    P("Harrera", "Container_small", -0.85f, 0.9f),
                    P("Koarentena", "Container_Big", 0.4f, -0.5f),
                    P("Koarentena", "Container_BigOpen", -0.1f, 0.2f),
                    P("Koarentena", "Box1", 0.8f, 0.3f, 0f, true),
                    P("Koarentena", "Container_small", -0.5f, -0.85f, 90f),
                    P("Biltegia", "Supply_box", -1f, 1f),
                    P("Biltegia", "Container_Big", 0.2f, 0.6f),
                    P("Biltegia", "Container_BigOpen", 0.1f, -0.2f),
                    P("Biltegia", "Rack", 0.95f, 0.7f),
                    P("Irteera", "Vents", 1f, 1f),
                    P("Irteera", "Container_Big", -1f, 0.9f),
                },
                Apaingarriak = ap.ToArray(),
                Kamerak = new[]
                {
                    K("Esnatzea", -2.6f, 7.4f, -0.5f, 9.6f),
                    K("Harrera", 4.3f, 7.4f, 7.8f, 9f),
                    K("Ataria_errebelazioa", 6.8f, 9f, 12f, 9.6f, 1.65f, 2.6f),
                    K("Atrioa", 8.4f, 6.5f, 15f, 11f, 1.65f, 3f),
                    K("Atrioa_solairuartetik", 14.2f, 7.0f, 10.5f, 10.5f, 5.3f, 2.2f),
                    K("Kontentzioa", 13.7f, 8.3f, 12f, 10f),
                    K("Biologia", 8.4f, 3.4f, 11.5f, 5.6f),
                    K("Zerbitzariak", 8.4f, 12.4f, 11.5f, 14.6f),
                    K("Kontrola", 12.4f, 12.4f, 15.5f, 14.6f),
                    K("Koarentena", 16.4f, 7.4f, 19.5f, 10.6f, 1.65f, 3f),
                    K("Biltegia", 1.6f, 13.4f, -2.5f, 15.6f),
                    K("Irteera", 17.3f, 14.4f, 19.6f, 16.6f),
                },
                Misioa = new MisioDef
                {
                    Izena = "1. misioa: Laborategia (prototipoa)",
                    Hurrengoa = null,
                    SpawnX = -1.5f,
                    SpawnZ = 8.5f,
                    SpawnYaw = 90f,
                    IrteeraX = 19.3f,
                    IrteeraZ = 15.5f,
                    Faseak = new[]
                    {
                        new MisioFaseDef { Deskribapena = "Lortu segurtasun-kodea zerbitzari-gelan", Helburuak = new[] { "kodea" } },
                        new MisioFaseDef { Deskribapena = "Aktibatu segurtasun-terminala kontrol-gelan", Helburuak = new[] { "segurtasuna" } },
                    },
                    Terminalak = new[]
                    {
                        new MisioTerminalDef { Id = "kodea", Izena = "Segurtasun-kodea deskargatu", Sala = "Zerbitzariak", X = 11.5f, Z = 14.5f, Yaw = 0f },
                        new MisioTerminalDef { Id = "segurtasuna", Izena = "Energiarako sarbidea desblokeatu", Sala = "Kontrola", X = 14.5f, Z = 14.45f, Yaw = 0f },
                    },
                    Bildumak = new List<Vector3>
                    {
                        new Vector3(-2.6f, 1f, 13.5f),
                        new Vector3(15.3f, Solairua + 1f, 11.5f),
                        new Vector3(12.6f, 1f, 10.6f),
                        new Vector3(8.6f, 1f, 4.6f),
                    },
                    Markak = new List<(MarkaMota, Vector3)>
                    {
                        (MarkaMota.Etsaia, new Vector3(18f, 0f, 9f)),
                        (MarkaMota.Etsaia, new Vector3(19f, 0f, 10f)),
                        (MarkaMota.Etsaia, new Vector3(17.5f, 0f, 8f)),
                        (MarkaMota.Etsaia, new Vector3(12f, 0f, 8f)),
                        (MarkaMota.Etsaia, new Vector3(9.5f, 0f, 13.5f)),
                        (MarkaMota.Kobertura, new Vector3(18.5f, 0f, 8.5f)),
                        (MarkaMota.Kobertura, new Vector3(13.5f, 0f, 8f)),
                        (MarkaMota.Arriskua, new Vector3(12.8f, 0f, 10.55f)),
                    },
                },
            };
        }

        /// <summary>
        /// A5 bilakaera: GAURKO M1-etik abiatuta (Mision01), aldaketa txikienak bakarrik. Gela, misio, terminal, bilduma, borroka-arena,
        /// kontrola, irteera eta blokeoa berdin geratzen dira. Aldatzen dena: erdiko lotune-sarea (J1, J2, J3 eta haien 9 hodiak) kendu eta
        /// laborategi nagusia atrio bihurtzen da (6 × 8 gelaxka, 7,5 m), gela guztien bilgune: sarrera Harreratik, solairuartea L-an,
        /// kontentzio-ganbera beirazkoa erdian eta zerbitzari-gelarako beirateak. Mantentze-laberintoaren sugea bi trenkada bihurtzen da.
        /// </summary>
        private static MailaDef Mision01Bilakaera()
        {
            Color zuria = new Color(0.82f, 0.92f, 1f);
            Color ziana = new Color(0.3f, 0.85f, 1f);
            Color iluna = new Color(0.25f, 0.4f, 0.8f);
            Color gorria = new Color(1f, 0.15f, 0.1f);
            const string Atrioa = "LabNagusia";
            const float Solairua = 3.6f;
            var kenduak = new HashSet<string> { "J1", "J2", "J3" };

            MailaDef d = Mision01Jatorrizkoa();
            d.Izena = "09_M1_Bilakaera";
            d.Karpeta = EszenaKarpeta + "Proba/";
            d.Aurrizkia = "M1B";
            d.Giroa = new Color(0.06f, 0.08f, 0.115f);
            d.LainoDentsitatea = 0.018f;
            d.LainoKolorea = new Color(0.04f, 0.06f, 0.09f);

            // Gelak: lotuneak kendu; laborategi nagusia (14,10 3×4) atrio bihurtu (11,6 6×8), lotuneen lekuan.
            d.Gelak = d.Gelak.Where(g => !kenduak.Contains(g.Izena))
                .Select(g => g.Izena == Atrioa ? G(Atrioa, 11, 6, 6, 8, "LABNAGUSIA", zuria, 5.5f, ilarak: 3, panela: "PF_ArgiPanela_Ziana") : g)
                .ToArray();

            // Loturak: lotuneei lotutakoak kendu, eta haien ordez lau hodi labur atriora.
            d.Loturak = d.Loturak.Where(l => !kenduak.Contains(l.A) && !kenduak.Contains(l.B))
                .Concat(new[]
                {
                    L("Harrera", I, 12, Atrioa, false, false, HodiArgia.Argitua, zuria),
                    L("Lab1", I, 16, Atrioa, true, true, HodiArgia.Erdia, zuria),
                    L(Atrioa, E, 6, "J4", false, false, HodiArgia.Erdia, ziana),
                    L("Mantentzea", E, 8, Atrioa, false, false, HodiArgia.Iluna, iluna),
                })
                .ToArray();

            // Atriotik zerbitzari-gelara zuzenean (horma partekatua): erdiko gelaxka irekidura, beirateak alboetan (lehen 11 eta 12).
            d.Irekidurak = new[] { O(Atrioa, E, 11, 3.2f) };
            d.Leihoak = new[] { W(Atrioa, E, 10), W(Atrioa, E, 12), W("Zerbitzariak", M, 10), W("Zerbitzariak", M, 12) };

            // Mantentze-gela: sugea kendu; erdiko trenkada eta iparraldeko apal-lerroa geratzen dira (estaldura, itsurik gabe).
            d.BarneHormak = new[]
            {
                HV("Mantentzea", 2, 8), HV("Mantentzea", 2, 9),
                HH("Mantentzea", 3, 10),
                // Kontentzio-ganbera beirazkoa (13..15 × 9..11), 5 m. Ekialdeko iparraldeko panela falta da: kontentzioa hautsita.
                HHb(Atrioa, 13, 9, 5f), HHb(Atrioa, 14, 9, 5f),
                HHb(Atrioa, 13, 11, 5f), HHb(Atrioa, 14, 11, 5f),
                HVb(Atrioa, 13, 9, 5f), HVb(Atrioa, 13, 10, 5f),
                HVb(Atrioa, 15, 9, 5f),
            };

            // Solairuartea L-an: iparraldeko begiratokia (borroka-arenarako sarbidearen gainean) eta mendebaldeko pasabidea.
            d.Plataformak = new[]
            {
                Plat(Atrioa, 11f, 12.3f, 17f, 14f, Solairua),
                Plat(Atrioa, 11f, 6.8f, 11.9f, 12.3f, Solairua),
                Plat(Atrioa, 13f, 9f, 15f, 11f, 5.2f),
            };
            d.Barandak = new[]
            {
                Bar(Atrioa, 11f, 6.8f, 11.9f, 6.8f, Solairua),
                Bar(Atrioa, 11.9f, 6.8f, 11.9f, 12.3f, Solairua),
                Bar(Atrioa, 12.82f, 12.3f, 17f, 12.3f, Solairua),
                // A10.4: mendebaldeko pasabidetik eskailerara arteko tartea (1,05 m) begiratokiaren hegoaldeko ertzean: ez zegoen (3,6 m-ko erorketa).
                Bar(Atrioa, 11.9f, 12.3f, 12.18f, 12.3f, Solairua),
            };
            d.Eskailerak = new[]
            {
                new MailaEskailera { Sala = Atrioa, X = 12.5f, Z = 12.3f, Alde = I, Y0 = 0f, Y1 = Solairua, Zabalera = 2.4f },
            };

            // Apaingarriak: gaurko guztiak (probetak, datu-nukleoak, pantailak) atrioko pantaila zaharra izan ezik; gehi atrioaren egitura.
            var ap = d.Apaingarriak.Where(a => !(a.Sala == Atrioa && a.Prefab == "PF_Pantaila_Urdina")).ToList();
            ap.Add(A(Atrioa, "PF_Pantaila_Urdina", 14f, 5.6f, 13.95f, 0f, 9f, 2.4f, 0.05f));
            ap.Add(A(Atrioa, "PF_Oina", 14f, 0.25f, 10f, 0f, 3f, 0.5f, 3f, true));
            ap.Add(A(Atrioa, "PF_Nukleoa", 14f, 2.3f, 10f, 0f, 0.9f, 3.4f, 0.9f));
            ap.Add(A(Atrioa, "PF_Beira_Zilindroa", 14f, 2.55f, 10f, 0f, 2.6f, 4.1f, 2.6f, true));
            ap.Add(A(Atrioa, "PF_Oina", 14f, 4.75f, 10f, 0f, 3f, 0.4f, 3f));
            // Habeak sabaian, argi-panelen artean: bi luzetara (x = 13, 15) eta hiru zeharka (z = 8, 10, 12).
            foreach (float x in new[] { 13f, 15f })
            {
                ap.Add(A(Atrioa, "PF_Zutabea", x, 7.2f, 10f, 0f, 0.45f, 0.55f, 29.9f));
            }

            foreach (float z in new[] { 8f, 10f, 12f })
            {
                ap.Add(A(Atrioa, "PF_Zutabea", 14f, 7.2f, z, 0f, 22.4f, 0.55f, 0.45f));
            }

            // Zutabeak hormetan, ateen eta beirateen artean.
            foreach ((float x, float z) in new[] { (11.12f, 10f), (11.12f, 12f), (16.88f, 8.5f), (16.88f, 13.5f), (14f, 6.12f), (13f, 13.88f) })
            {
                ap.Add(A(Atrioa, "PF_Zutabea", x, 3.75f, z, 0f, 0.45f, 7.5f, 0.45f, true));
            }

            d.Apaingarriak = ap.ToArray();

            // Propak: atrioko biak lekuz aldatu (lehen ganbera barruan geratuko ziren); besteak berdin.
            d.Propak = d.Propak.Where(p => p.Sala != Atrioa)
                .Concat(new[] { P(Atrioa, "Rack", 0.75f, -0.35f), P(Atrioa, "Old_computer", -0.85f, -0.85f) })
                .ToArray();

            d.ArgiGehigarriak = new[]
            {
                new MailaArgi { Izena = "Argia_Kontentzioa", X = 14f, Y = 3.4f, Z = 10f, Kolorea = gorria, Intentsitatea = 7f, Tartea = 10f, Pultsua = true },
                new MailaArgi { Izena = "Argia_Galeria", X = 15.5f, Y = 3f, Z = 13.1f, Kolorea = ziana, Intentsitatea = 2.5f, Tartea = 6f },
                new MailaArgi { Izena = "Argia_Solairuartea", X = 13.5f, Y = 5.8f, Z = 13.2f, Kolorea = ziana, Intentsitatea = 5f, Tartea = 14f },
            };

            // Kamerak: gaurkoak (konparatzeko), laborategi nagusiarena izan ezik; gehi atrioarenak.
            d.Kamerak = d.Kamerak.Where(k => k.Izena != Atrioa)
                .Concat(new[]
                {
                    K("Atrioa_sarrera", 12.5f, 6.3f, 14.5f, 12f, 1.65f, 3f),
                    K("Atrioa_solairuartetik", 16.4f, 13.6f, 13f, 8f, 5.3f, 2f),
                    K("Kontentzioa", 16.3f, 8.3f, 14f, 10f),
                })
                .ToArray();

            // Misioa: berdina. Atrioko etsaia eta arrisku-marka ganberatik kanpo/barrura egokitu.
            d.Misioa.Izena = "1. misioa: Laborategia (bilakaera)";
            d.Misioa.Hurrengoa = null;
            d.Misioa.Markak = d.Misioa.Markak
                .Select(m => m.Item2 == new Vector3(14.6f, 0f, 11f) ? (m.Item1, new Vector3(16f, 0f, 8.5f))
                    : m.Item2 == new Vector3(13f, 0f, 6.5f) ? (m.Item1, new Vector3(14.6f, 0f, 10.6f)) : m)
                .ToList();
            return d;
        }
    }
}
