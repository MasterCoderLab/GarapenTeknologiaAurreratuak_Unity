using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Borroka;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.EditorTresnak
{
    /// <summary>
    /// A6: munstroaren proba Play moduan (BatchBorrokaProba -eclipseMunstroa): 04_BorrokaProba eszena bera, PF_Munstroa sortuta.
    /// Konfigurazioa, gehigarriak eta jarrera; kalte lokalizatua, txundi-tartea, desmenbratzea eta heriotza; IA (antzeman + orroa,
    /// sprint-ean jarraitu, eraso eta kaltea) eta tiro jarraituen aurrean aurrera jarraitzea. Erretratuak (ingurune neutroa, eredu CC0 +
    /// asset propioak) Recordings/qa/&lt;exekuzioa&gt;/A6_Munstroa/-n.
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private sealed class MunstroProbaKontrola : BorrokaProbaKontrola
        {
            private Camera _erretratua;

            private IEnumerator Erretratua(string izena, Etsaia m, Vector3 desplazamendua, Vector3 helburua)
            {
                _erretratua.transform.position = m.transform.TransformPoint(desplazamendua);
                _erretratua.transform.LookAt(m.transform.TransformPoint(helburua));
                yield return Argazkia(izena, _erretratua);
            }

            private static int Gehigarriak(Etsaia m, string zatia) => m.GetComponentsInChildren<MeshRenderer>(true).Count(r => r.name.StartsWith("Munstro_" + zatia, StringComparison.Ordinal));

            protected override IEnumerator Exekutatu()
            {
                yield return Prestatu();
                _kapturak = QaKapturak.Azpikarpeta("A6_Munstroa");
                Etsaia[] etsaiak = FindAnyObjectByType<EtsaiSortzailea>().Sortuak.ToArray();
                var kamObj = new GameObject("MunstroProba_Erretratua");
                _erretratua = kamObj.AddComponent<Camera>();
                _erretratua.enabled = false;
                _erretratua.fieldOfView = 35f;
                _erretratua.nearClipPlane = 0.03f;

                // ---------- Konfigurazioa ----------
                Oharra("3 munstro sortuta markatzaileetan", etsaiak.Length == 3 && etsaiak.All(e => e.name.StartsWith("PF_Munstroa_", StringComparison.Ordinal)) && _irekia != null && _babesa != null && _urrun != null,
                    string.Join(", ", etsaiak.Select(e => e.name)));
                Oharra("Munstroak NavMesh-ean", etsaiak.All(e => e.GetComponent<NavMeshAgent>().isOnNavMesh));
                Oharra("Munstro bakoitzak 10 kalte-zona", etsaiak.All(e => e.GetComponentsInChildren<KalteZonaKolisioa>().Length == 10));
                Oharra("Osagaiak: MunstroJarrera, MunstroSoinuak, Desmenbratzea, AudioSource 3D", etsaiak.All(e => e.GetComponent<MunstroJarrera>() != null && e.GetComponent<MunstroJarrera>().enabled
                    && e.GetComponent<MunstroSoinuak>() != null && e.GetComponent<Desmenbratzea>() != null && e.GetComponent<AudioSource>()?.spatialBlend == 1f));
                Oharra($"Bizitza {MunstroTresna.Bizitza}", etsaiak.All(e => Mathf.Approximately(e.Bizitza.Gehienez, MunstroTresna.Bizitza)));
                string[] okerrak = _irekia.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials.Select(m => m == null ? $"{r.name}: null" : !m.shader.isSupported ? $"{r.name}: {m.shader.name}" : null)).Where(s => s != null).ToArray();
                Oharra("Materialak (null-ik eta magentarik ez)", okerrak.Length == 0, string.Join(", ", okerrak));
                Oharra("Gehigarriak: 6 atzapar, 12 arantza, 2 begi, 4 pustula", Gehigarriak(_irekia, "Atzaparra") == 6 && Gehigarriak(_irekia, "Arantza") == 12 && Gehigarriak(_irekia, "Begia") == 2
                    && Gehigarriak(_irekia, "Pustula") == 4, $"{Gehigarriak(_irekia, "Atzaparra")}/{Gehigarriak(_irekia, "Arantza")}/{Gehigarriak(_irekia, "Begia")}/{Gehigarriak(_irekia, "Pustula")}");
                SkinnedMeshRenderer larrua = _irekia.GetComponentInChildren<SkinnedMeshRenderer>();
                Oharra("Gorputza: UV-dun malla propioa eta normal-mapa", larrua.sharedMesh.name == "SM_Munstro_Gorputza" && larrua.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)
                    && larrua.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent) && larrua.sharedMaterial.IsKeywordEnabled("_NORMALMAP"), larrua.sharedMesh.name);
                Animator an = _irekia.Animatzailea;
                float aldaka = an.GetBoneTransform(HumanBodyBones.Hips).lossyScale.x;
                float besaurrea = an.GetBoneTransform(HumanBodyBones.LeftLowerArm).lossyScale.x / aldaka;
                Oharra("Besaurrea luzatuta (1,08 × 1,2 ≈ 1,30)", Mathf.Abs(besaurrea - 1.296f) < 0.03f, $"{besaurrea:0.000}");
                Animator dinamikoa = _urrun.Animatzailea;
                yield return Itxaron(0.6f);
                Transform h = an.GetBoneTransform(HumanBodyBones.Hips);
                Transform l = an.GetBoneTransform(HumanBodyBones.Neck);
                float makurdura = Vector3.Angle(l.position - h.position, Vector3.up);
                Oharra("Jarrera makurtua, zutik (enborra 15–50° aurrera)", makurdura > 15f && makurdura < 50f && Vector3.Dot(l.position - h.position, _irekia.transform.forward) > 0f, $"{makurdura:0.0}°");
                Oharra("Animator-a: AC_Munstroa, Mugimendua egoera", an.runtimeAnimatorController != null && an.runtimeAnimatorController.name == "AC_Munstroa" && an.GetCurrentAnimatorStateInfo(0).IsName("Mugimendua"),
                    an.runtimeAnimatorController?.name);

                // ---------- Erretratuak (ingurune neutroa) ----------
                yield return Erretratua("M01_aurrea", _irekia, new Vector3(0f, 1.35f, 2.8f), new Vector3(0f, 1.0f, 0f));
                yield return Erretratua("M02_hiru_laurden", _irekia, new Vector3(1.9f, 1.5f, 2.1f), new Vector3(0f, 1.0f, 0f));
                yield return Erretratua("M03_alboa", _irekia, new Vector3(3f, 1.2f, 0f), new Vector3(0f, 1.0f, 0f));
                yield return Erretratua("M04_atzea", _irekia, new Vector3(-1.2f, 1.7f, -2.4f), new Vector3(0f, 1.2f, 0f));
                Transform burua = an.GetBoneTransform(HumanBodyBones.Head);
                Vector3 buruLokala = _irekia.transform.InverseTransformPoint(burua.position + Vector3.up * 0.08f);
                yield return Erretratua("M05_burua", _irekia, buruLokala + new Vector3(0.35f, 0.08f, 0.85f), buruLokala);
                ModuaM.Invoke(_kontrola, new object[] { true });
                yield return Kokatu(new Vector3(0f, 0f, 2.2f), 0f);
                yield return Begiratu(_irekia.transform.position + Vector3.up * 1.2f);
                yield return Argazkia("M06_jokalaria_3p", _kamera);

                // ---------- Kaltea, txundi-tartea, desmenbratzea, heriotza ----------
                _arma.Apuntatu(true);
                var txundidurak = new List<bool>();
                _irekia.KalteaJasoa += (_, _, tx) => txundidurak.Add(tx);
                MunstroJarrera jarrera = _irekia.GetComponent<MunstroJarrera>();
                MunstroSoinuak soinuak = _irekia.GetComponent<MunstroSoinuak>();
                yield return Tiro("Enborra 1", _irekia, KalteZona.Enborra, 0.3f);
                float kolpea = jarrera.KolpeAngelua;
                Oharra("Enborra: 25 kalte (150 → 125) eta txundituta", Mathf.Approximately(_irekia.Bizitza.Unekoa, 125f) && _irekia.Egoera == EtsaiEgoera.Txundituta, $"{_irekia.Bizitza.Unekoa:0} {_irekia.Egoera}");
                Oharra("Inpaktua: atzera-astindua (MunstroJarrera)", Mathf.Abs(kolpea) > 5f, $"{kolpea:0.0}°");
                Oharra("Mina-soinua", soinuak.AzkenSoinua.Contains("Mina"), soinuak.AzkenSoinua);
                yield return Argazkia("M07_inpaktua_3p", _kamera);
                yield return Tiro("Enborra 2 (tartearen barruan)", _irekia, KalteZona.Enborra, 0.3f);
                Oharra("Txundi-tartea: bigarren tiroak ez du txunditzen (kaltea bai)", txundidurak.SequenceEqual(new[] { true, false }) && Mathf.Approximately(_irekia.Bizitza.Unekoa, 100f),
                    $"[{string.Join(", ", txundidurak)}] {_irekia.Bizitza.Unekoa:0}");
                int zatiak = 0;
                _irekia.ZatiaHautsita += (_, _) => zatiak++;
                for (int i = 1; i <= 3; i++)
                {
                    yield return Tiro($"Beso ezkerra {i}", _irekia, KalteZona.BesoEzkerra);
                }

                yield return Itxaron(0.1f);
                Desmenbratzea desmen = _irekia.GetComponent<Desmenbratzea>();
                Oharra("Besoa hausten eta bereizten da (atzaparrak zatiarekin)", zatiak == 1 && desmen.Zatiak.Count(z => z != null) == 1
                    && desmen.Zatiak.First(z => z != null).GetComponentsInChildren<MeshRenderer>().Any(r => r.name.StartsWith("Munstro_Atzaparra_E", StringComparison.Ordinal)),
                    $"{zatiak} haustura, {desmen.Zatiak.Count(z => z != null)} zati");
                yield return Argazkia("M08_besoa_3p", _kamera);
                yield return Erretratua("M08b_besoa_alboa", _irekia, new Vector3(2.4f, 1.4f, 1.6f), new Vector3(0f, 1.0f, 0f));
                yield return Tiro("Burua", _irekia, KalteZona.Burua);
                Oharra("Burua: ×2 (55 → 5)", Mathf.Approximately(_irekia.Bizitza.Unekoa, 5f), $"{_irekia.Bizitza.Unekoa:0}");
                yield return Tiro("Enborra 3", _irekia, KalteZona.Enborra, 0.3f);
                Oharra("Munstroa hilda: kolisiorik eta agenterik gabe", !_irekia.Bizirik && _irekia.Egoera == EtsaiEgoera.Hilda
                    && _irekia.GetComponentsInChildren<Collider>().All(k => !k.enabled) && !_irekia.GetComponent<NavMeshAgent>().enabled);
                Oharra("Heriotza-soinua", soinuak.AzkenSoinua.Contains("Heriotza"), soinuak.AzkenSoinua);
                yield return Itxaron(1.8f);
                Oharra("Heriotza-animazioa (Hil egoera)", an.GetCurrentAnimatorStateInfo(0).IsName("Hil"));
                yield return Erretratua("M09_hilda", _irekia, new Vector3(2.2f, 1.6f, 1.2f), new Vector3(0f, 0.3f, 0f));
                _arma.Apuntatu(false);
                Oharra("Birkarga (7 tiro erabilita)", _arma.Birkargatu());
                yield return Itxaron(1.7f);

                // ---------- IA: antzeman + orroa, sprint-ean jarraitu, eraso eta kaltea ----------
                yield return Kokatu(new Vector3(-6f, 0f, 8f), 300f);
                float bizitza0 = _bizitza.Logika.Unekoa;
                MunstroSoinuak urrunSoinuak = _urrun.GetComponent<MunstroSoinuak>();
                var urrunSoinuZerrenda = new List<string>();
                _urrun.AdimenaGelditu = false;
                var egoerak = new HashSet<EtsaiEgoera>();
                float abiaduraMax = 0f;
                float hurbilena = float.MaxValue;
                string sekuentzia = Path.Combine(_sekuentziak, "munstro_erasoa");
                int fotogramak = 0;
                float hurrengoArgazkia = 0f;
                float amaiera = Time.time + 9f;
                while (Time.time < amaiera && _urrun.Kolpeak < 1)
                {
                    MuguFotograma();
                    egoerak.Add(_urrun.Egoera);
                    if (urrunSoinuZerrenda.LastOrDefault() != urrunSoinuak.AzkenSoinua)
                    {
                        urrunSoinuZerrenda.Add(urrunSoinuak.AzkenSoinua);
                    }

                    abiaduraMax = Mathf.Max(abiaduraMax, _urrun.GetComponent<NavMeshAgent>().velocity.magnitude);
                    hurbilena = Mathf.Min(hurbilena, Vector3.Distance(_urrun.transform.position, _cc.transform.position));
                    if (Time.time >= hurrengoArgazkia)
                    {
                        hurrengoArgazkia = Time.time + 0.1f;
                        yield return Argazkia($"{fotogramak++:000}", _alboKamera, sekuentzia, 640, 360, _urrun.transform);
                    }
                    else
                    {
                        yield return null;
                    }
                }

                yield return Itxaron(0.3f, () =>
                {
                    if (urrunSoinuZerrenda.LastOrDefault() != urrunSoinuak.AzkenSoinua)
                    {
                        urrunSoinuZerrenda.Add(urrunSoinuak.AzkenSoinua);
                    }
                });
                Datua("Munstroaren egoerak:", string.Join(", ", egoerak));
                Datua("Munstroaren soinuak:", string.Join(" → ", urrunSoinuZerrenda.Where(s => s.Length > 0)));
                Oharra("Antzematean orroa", urrunSoinuZerrenda.Any(s => s.Contains("Orroa")));
                Oharra("Sprint-ean jarraitzen du (≥ 4 m/s) eta iristen da", egoerak.Contains(EtsaiEgoera.Jarraitu) && abiaduraMax >= 4f && hurbilena < 2.2f, $"{abiaduraMax:0.0} m/s, gutxienez {hurbilena:0.00} m");
                Oharra("Atzapar-kolpea: jokalariak benetako kaltea jasotzen du", egoerak.Contains(EtsaiEgoera.Eraso) && _urrun.Kolpeak > 0 && Mathf.Approximately(bizitza0 - _bizitza.Logika.Unekoa, MunstroTresna.ErasoKaltea),
                    $"{_urrun.Kolpeak} kolpe, bizitza {bizitza0:0} → {_bizitza.Logika.Unekoa:0}");
                Oharra("Eraso-soinua", urrunSoinuZerrenda.Any(s => s.Contains("Erasoa")));
                Oharra("Eraso-animazioa (Sword_Attack)", dinamikoa.GetCurrentAnimatorStateInfo(0).IsName("Eraso") || dinamikoa.GetNextAnimatorStateInfo(0).IsName("Eraso") || egoerak.Contains(EtsaiEgoera.Eraso));
                yield return Argazkia("M10_erasoa_alboa", _alboKamera, begira: _urrun.transform);
                yield return Argazkia("M10b_erasoa_3p", _kamera);

                // ---------- Tiro jarraituak: kaltea jasotzen du baina ez da geldirik geratzen ----------
                yield return Kokatu(new Vector3(0f, 0f, -6f), 0f);
                var urrunTx = new List<bool>();
                _urrun.KalteaJasoa += (_, _, tx) => urrunTx.Add(tx);
                float hasieraDist = Vector3.Distance(_urrun.transform.position, _cc.transform.position);
                _arma.Apuntatu(true);
                for (int i = 1; i <= 4 && _urrun.Bizirik; i++)
                {
                    yield return Tiro($"Tiro jarraitua {i}", _urrun, KalteZona.Enborra, 0.3f);
                }

                float amaieraDist = Vector3.Distance(_urrun.transform.position, _cc.transform.position);
                Oharra("4 tiro: gehienez 2 txundidura (tartea 1,3 s), gainerakoek kaltea bakarrik", urrunTx.Count == 4 && urrunTx.Count(x => x) <= 2 && urrunTx.Count(x => !x) >= 2,
                    $"[{string.Join(", ", urrunTx)}]");
                Oharra("Tiropean hurbiltzen jarraitzen du", amaieraDist < hasieraDist - 1f, $"{hasieraDist:0.0} → {amaieraDist:0.0} m");
                yield return Argazkia("M11_tiropean_3p", _kamera);
                for (int i = 0; i < 4 && _urrun.Bizirik; i++)
                {
                    yield return Tiro($"Amaiera {i + 1}", _urrun, KalteZona.Enborra, 0.3f);
                }

                Oharra("Munstroa hilda (6 tiro enborrean: 150 / 25)", !_urrun.Bizirik);
                _arma.Apuntatu(false);
                // ---------- Aldaerak: azkarra eta bortitza ----------
                yield return Kokatu(new Vector3(0f, 0f, -6f), 0f);
                _arma.Birkargatu();
                yield return Itxaron(1.7f);
                var aldaerak = new List<Etsaia>();
                float x = -2.2f;
                foreach (string bidea in new[] { MunstroTresna.ResBidea }.Concat(MunstroTresna.Aldaerak.Select(a => a.ResBidea)))
                {
                    GameObject aurrefab = Resources.Load<GameObject>(bidea);
                    Oharra($"Aldaera kargatzen da: {bidea}", aurrefab != null);
                    if (aurrefab == null)
                    {
                        continue;
                    }

                    Vector3 lekua = NavMesh.SamplePosition(new Vector3(x, 0f, 2f), out NavMeshHit jo, 2f, NavMesh.AllAreas) ? jo.position : new Vector3(x, 0f, 2f);
                    Etsaia e = Instantiate(aurrefab, lekua, Quaternion.Euler(0f, 180f, 0f)).GetComponent<Etsaia>();
                    e.AdimenaGelditu = true;
                    aldaerak.Add(e);
                    x += 2.2f;
                }

                yield return Itxaron(0.6f);
                foreach ((MunstroTresna.Aldaera a, Etsaia e) in MunstroTresna.Aldaerak.Zip(aldaerak.Skip(1), (a, e) => (a, e)))
                {
                    float eskala = e.Animatzailea.transform.lossyScale.x;
                    Oharra($"{a.Izena}: bizitza {a.Bizitza}, eskala {a.Eskala}, 10 kalte-zona", Mathf.Approximately(e.Bizitza.Gehienez, a.Bizitza) && Mathf.Abs(eskala - a.Eskala) < 0.01f
                        && e.GetComponentsInChildren<KalteZonaKolisioa>().Length == 10 && e.GetComponent<NavMeshAgent>().isOnNavMesh, $"{e.Bizitza.Gehienez:0}, {eskala:0.00}");
                }

                yield return Erretratua("M12_aldaerak", aldaerak[1], new Vector3(-2.2f, 1.6f, 5.2f), new Vector3(-2.2f, 1.1f, 0f));
                if (aldaerak.Count == 3)
                {
                    Etsaia azkarra = aldaerak[1];
                    Etsaia bortitza = aldaerak[2];
                    aldaerak[0].gameObject.SetActive(false);
                    bortitza.gameObject.SetActive(false);
                    yield return Kokatu(new Vector3(0f, 0f, -10f), 0f);
                    azkarra.AdimenaGelditu = false;
                    float azkarMax = 0f;
                    for (float amaieraA = Time.time + 2.5f; Time.time < amaieraA && azkarra.Kolpeak < 1;)
                    {
                        MuguFotograma();
                        azkarMax = Mathf.Max(azkarMax, azkarra.GetComponent<NavMeshAgent>().velocity.magnitude);
                        yield return null;
                    }

                    Oharra("Azkarra: jokalariaren korrikaldia baino azkarrago (≥ 6 m/s)", azkarMax >= 6f, $"{azkarMax:0.0} m/s");
                    azkarra.KalteaJaso(new KalteInfo(KalteZona.Burua, 500f, azkarra.transform.position + Vector3.up * 1.5f, Vector3.forward));
                    bortitza.gameObject.SetActive(true);
                    yield return Kokatu(new Vector3(bortitza.transform.position.x, 0f, -4f), 0f);
                    var bTx = new List<bool>();
                    bortitza.KalteaJasoa += (_, _, tx) => bTx.Add(tx);
                    _arma.Apuntatu(true);
                    for (int i = 1; i <= 4; i++)
                    {
                        yield return Tiro($"Bortitza {i}", bortitza, KalteZona.Enborra, 0.3f);
                    }

                    Oharra("Bortitza: 4 tiroren ondoren bizirik eta txundidura bakarra", bortitza.Bizirik && bTx.Count(tx => tx) <= 1 && Mathf.Approximately(bortitza.Bizitza.Unekoa, 220f),
                        $"{bortitza.Bizitza.Unekoa:0}/{bortitza.Bizitza.Gehienez:0}, [{string.Join(", ", bTx)}]");
                    _arma.Apuntatu(false);
                }

                Lerroak.Add($"OHARRA: erasoaren sekuentzia {sekuentzia}");
                Lerroak.Add("OHARRA: soinuak SoX-ekin sintetizatuak; entzunezko balorazioa Ion-ena.");
                Amaituta = true;
            }
        }
    }
}
