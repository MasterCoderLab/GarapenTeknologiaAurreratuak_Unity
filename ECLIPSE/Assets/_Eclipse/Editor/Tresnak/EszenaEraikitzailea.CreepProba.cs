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
    /// A7: Creep munstroaren proba Play moduan (BatchBorrokaProba -eclipseCreep), 04_BorrokaProba-n. Integrazio itsua: METRIKAK bakarrik
    /// (altuera, oinak lurrean, erroa lekuan, zonak, kaltea, IA, heriotza). Erretratuak gordetzen dira Ion-ek ikus ditzan; Claude-k ez ditu irekitzen.
    /// </summary>
    public static partial class EszenaEraikitzailea
    {
        private sealed class CreepProbaKontrola : BorrokaProbaKontrola
        {
            private Camera _erretratua;

            private IEnumerator Erretratua(string izena, Etsaia m, Vector3 desplazamendua, Vector3 helburua)
            {
                _erretratua.transform.position = m.transform.TransformPoint(desplazamendua);
                _erretratua.transform.LookAt(m.transform.TransformPoint(helburua));
                yield return Argazkia($"ION_{izena}", _erretratua);
            }

            private static Bounds Muga(Etsaia e)
            {
                Renderer[] rr = e.GetComponentsInChildren<SkinnedMeshRenderer>();
                Bounds b = rr[0].bounds;
                foreach (Renderer r in rr)
                {
                    b.Encapsulate(r.bounds);
                }

                return b;
            }

            protected override IEnumerator Exekutatu()
            {
                yield return Prestatu();
                _kapturak = QaKapturak.Azpikarpeta("A7_Creep_ION");
                Etsaia[] etsaiak = FindAnyObjectByType<EtsaiSortzailea>().Sortuak.ToArray();
                _erretratua = new GameObject("CreepProba_Erretratua").AddComponent<Camera>();
                _erretratua.enabled = false;
                _erretratua.fieldOfView = 40f;
                MunstroTresna.CreepAldaera def = MunstroTresna.CreepAldaerak[0];

                Oharra("3 Creep sortuta", etsaiak.Length == 3 && etsaiak.All(e => e.name.StartsWith("PF_Munstroa_Creep_", StringComparison.Ordinal)) && _irekia != null && _urrun != null,
                    string.Join(", ", etsaiak.Select(e => e.name)));
                Oharra("NavMesh-ean eta 10 kalte-zona", etsaiak.All(e => e.GetComponent<NavMeshAgent>().isOnNavMesh && e.GetComponentsInChildren<KalteZonaKolisioa>().Length == 10));
                Oharra("Osagaiak: Soinuak, Harrapakina, AudioSource 3D", etsaiak.All(e => e.GetComponent<MunstroSoinuak>() != null && e.GetComponent<MunstroHarrapakina>() != null
                    && e.GetComponent<AudioSource>()?.spatialBlend == 1f));
                string[] okerrak = _irekia.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials.Select(m => m == null ? $"{r.name}: null" : !m.shader.isSupported || m.shader.name != "Universal Render Pipeline/Lit" && r is SkinnedMeshRenderer ? $"{r.name}: {m.shader.name}" : null)).Where(s => s != null).ToArray();
                Oharra("Materialak URP Lit (null-ik eta magentarik ez)", okerrak.Length == 0, string.Join(", ", okerrak));
                Animator an = _irekia.Animatzailea;
                yield return Itxaron(1.2f);
                Oharra("Animator-a: AC_Munstroa_Creep, Mugimendua", an.runtimeAnimatorController?.name == "AC_Munstroa_Creep" && an.GetCurrentAnimatorStateInfo(0).IsName("Mugimendua"));
                Bounds b = Muga(_irekia);
                float lurra = _irekia.transform.position.y;
                Datua("Creep geldirik:", $"altuera {b.size.y:0.00} m, zabalera {b.size.x:0.00} × {b.size.z:0.00}, behea {b.min.y - lurra:+0.00;-0.00} m");
                Oharra("Altuera zutik 1,6–3,0 m eta oinak lurrean (±0,2 m)", b.size.y >= 1.6f && b.size.y <= 3f && Mathf.Abs(b.min.y - lurra) <= 0.2f, $"{b.size.y:0.00} m, {b.min.y - lurra:+0.00;-0.00}");
                Transform burua = _irekia.GetComponentsInChildren<KalteZonaKolisioa>().First(z => z.Zona == KalteZona.Burua).transform;
                Oharra("Burua gorputzaren goiko erdian", burua.position.y - lurra > b.size.y * 0.5f, $"{burua.position.y - lurra:0.00} m");
                yield return Erretratua("C01_aurrea", _irekia, new Vector3(0f, 1.6f, 4f), new Vector3(0f, 1.1f, 0f));
                yield return Erretratua("C02_hiru_laurden", _irekia, new Vector3(2.6f, 1.8f, 2.8f), new Vector3(0f, 1.1f, 0f));
                yield return Erretratua("C03_alboa", _irekia, new Vector3(4f, 1.4f, 0f), new Vector3(0f, 1.1f, 0f));

                // ---------- Kaltea eta heriotza ----------
                ModuaM.Invoke(_kontrola, new object[] { true });
                yield return Kokatu(new Vector3(0f, 0f, 1f), 0f);
                _arma.Apuntatu(true);
                var tx = new List<bool>();
                _irekia.KalteaJasoa += (_, _, x) => tx.Add(x);
                float hp0 = _irekia.Bizitza.Unekoa;
                yield return Tiro("Enborra", _irekia, KalteZona.Enborra, 0.4f);
                Oharra("Enborra: 25 kalte eta txundituta", Mathf.Approximately(hp0 - _irekia.Bizitza.Unekoa, 25f) && _irekia.Egoera == EtsaiEgoera.Txundituta, $"{hp0:0} → {_irekia.Bizitza.Unekoa:0}");
                yield return Argazkia("ION_C04_inpaktua_3p", _kamera);
                float hp1 = _irekia.Bizitza.Unekoa;
                yield return Tiro("Burua", _irekia, KalteZona.Burua);
                Oharra("Burua: ×2 (50)", Mathf.Approximately(hp1 - _irekia.Bizitza.Unekoa, 50f), $"{hp1:0} → {_irekia.Bizitza.Unekoa:0}");
                for (int i = 0; i < 10 && _irekia.Bizirik; i++)
                {
                    yield return Tiro($"Enborra {i + 2}", _irekia, KalteZona.Enborra, 0.4f);
                }

                MunstroSoinuak soinuak = _irekia.GetComponent<MunstroSoinuak>();
                Oharra("Hilda: kolisiorik eta agenterik gabe, heriotza-soinua", !_irekia.Bizirik && _irekia.GetComponentsInChildren<Collider>().All(k => !k.enabled)
                    && !_irekia.GetComponent<NavMeshAgent>().enabled && soinuak.AzkenSoinua.Contains("Heriotza"), soinuak.AzkenSoinua);
                Oharra("EMP zelula utzi du", _irekia.GetComponent<MunstroHarrapakina>().Utzitakoa != null);
                OdolEfektuak odola = _irekia.GetComponent<OdolEfektuak>();
                Oharra("Odol-efektuak (URP): inpaktuetan eta heriotzan", odola != null && odola.Sortuak >= 3, odola != null ? $"{odola.Sortuak} efektu" : "osagairik ez");
                yield return Itxaron(2.6f);
                Oharra("Heriotza-animazioa (Hil)", an.GetCurrentAnimatorStateInfo(0).IsName("Hil"));
                yield return Erretratua("C05_hilda", _irekia, new Vector3(2.5f, 2f, 2f), new Vector3(0f, 0.3f, 0f));
                _arma.Apuntatu(false);
                _arma.Birkargatu();
                yield return Itxaron(1.7f);

                // ---------- IA: orroa, jarraitu, eraso; erroa lekuan ----------
                yield return Kokatu(new Vector3(-6f, 0f, 8f), 300f);
                float bizitza0 = _bizitza.Logika.Unekoa;
                MunstroSoinuak us = _urrun.GetComponent<MunstroSoinuak>();
                var soinuZerrenda = new List<string>();
                _urrun.AdimenaGelditu = false;
                Transform erroHezurra = _urrun.GetComponentsInChildren<Transform>().First(t => t.name == "Creep");
                float abiaduraMax = 0f, hurbilena = float.MaxValue, desplazMax = 0f;
                var egoerak = new HashSet<EtsaiEgoera>();
                string sekuentzia = Path.Combine(_sekuentziak, "ION_creep_erasoa");
                int fotogramak = 0;
                float hurrengoa = 0f;
                for (float amaiera = Time.time + 10f; Time.time < amaiera && _urrun.Kolpeak < 1;)
                {
                    MuguFotograma();
                    egoerak.Add(_urrun.Egoera);
                    if (soinuZerrenda.LastOrDefault() != us.AzkenSoinua)
                    {
                        soinuZerrenda.Add(us.AzkenSoinua);
                    }

                    abiaduraMax = Mathf.Max(abiaduraMax, _urrun.GetComponent<NavMeshAgent>().velocity.magnitude);
                    hurbilena = Mathf.Min(hurbilena, Vector3.Distance(_urrun.transform.position, _cc.transform.position));
                    Vector3 d = erroHezurra.position - _urrun.transform.position;
                    d.y = 0f;
                    desplazMax = Mathf.Max(desplazMax, d.magnitude);
                    if (Time.time >= hurrengoa)
                    {
                        hurrengoa = Time.time + 0.15f;
                        yield return Argazkia($"{fotogramak++:000}", _alboKamera, sekuentzia, 640, 360, _urrun.transform);
                    }
                    else
                    {
                        yield return null;
                    }
                }

                yield return Itxaron(0.4f, () =>
                {
                    if (soinuZerrenda.LastOrDefault() != us.AzkenSoinua)
                    {
                        soinuZerrenda.Add(us.AzkenSoinua);
                    }
                });
                Datua("Creep egoerak/soinuak:", $"{string.Join(", ", egoerak)} | {string.Join(" → ", soinuZerrenda.Where(x => x.Length > 0))}");
                Oharra("Antzematean orroa", soinuZerrenda.Any(x => x.Contains("Orroa")));
                Oharra($"Jarraitzen du (≥ {def.Jarraitu * 0.8f:0.0} m/s) eta iristen da", abiaduraMax >= def.Jarraitu * 0.8f && hurbilena < 2.6f, $"{abiaduraMax:0.0} m/s, {hurbilena:0.00} m");
                Oharra("Erroa lekuan oinez (erro-mugimendua baztertuta, < 0,6 m)", desplazMax < 0.6f, $"{desplazMax:0.00} m");
                Oharra("Kolpeak benetako kaltea", egoerak.Contains(EtsaiEgoera.Eraso) && _urrun.Kolpeak > 0 && Mathf.Approximately(bizitza0 - _bizitza.Logika.Unekoa, def.ErasoKaltea),
                    $"{bizitza0:0} → {_bizitza.Logika.Unekoa:0}");
                yield return Argazkia("ION_C06_erasoa_alboa", _alboKamera, begira: _urrun.transform);

                yield return Kokatu(new Vector3(0f, 0f, -6f), 0f);
                var utx = new List<bool>();
                _urrun.KalteaJasoa += (_, _, x) => utx.Add(x);
                _arma.Apuntatu(true);
                for (int i = 1; i <= 4 && _urrun.Bizirik; i++)
                {
                    yield return Tiro($"Tiro jarraitua {i}", _urrun, KalteZona.Enborra, 0.4f);
                }

                Oharra("Tiropean: gehienez 2 txundidura 4 tirotan", utx.Count == 4 && utx.Count(x => x) <= 2, $"[{string.Join(", ", utx)}]");
                for (int i = 0; i < 6 && _urrun.Bizirik; i++)
                {
                    yield return Tiro($"Amaiera {i + 1}", _urrun, KalteZona.Burua);
                }

                Oharra("Bigarren Creep-a hilda", !_urrun.Bizirik);
                Lerroak.Add("OHARRA: ION_* kapturak eta sekuentzia Ion-entzat dira (Asset Store, integrazio itsua): Claude-k ez ditu ireki.");
                Amaituta = true;
            }
        }
    }
}
