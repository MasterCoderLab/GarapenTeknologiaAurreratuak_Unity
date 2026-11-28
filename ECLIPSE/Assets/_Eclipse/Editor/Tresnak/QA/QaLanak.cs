using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Eclipse.Borroka;
using Eclipse.Proba;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Eclipse.EditorTresnak.QA
{
    /// <summary>
    /// QA lan bat: QaGidaria-k fotograma bakoitzean Urratsa deitzen du (true = amaituta). Denbora joko-denbora eskalatu gabean neurtzen da
    /// (pausan ere aurrera doa). Garbitu-k lanak sakatutako guztia askatzen du beti (amaieran, salbuespenean edo Play modutik irtetean).
    /// </summary>
    public abstract class QaLana
    {
        public readonly TaskCompletionSource<object> Emaitza = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
        public float Hasiera = -1f;
        public float Muga = 30f;
        public string Izena = "lana";

        public abstract bool Urratsa(float t);

        public virtual void Garbitu()
        {
        }

        public virtual object Amaiera(bool muga) => new { lana = Izena, denboraMuga = muga };

        protected static EsploratzaileKontrola JokalariaBehar()
        {
            EsploratzaileKontrola j = QaEgoera.Jokalaria();
            if (j == null)
            {
                throw new InvalidOperationException("Ez dago jokalaririk eszenan (misio bat kargatuta?)");
            }

            return j;
        }

        protected static Vector3 Lau(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }

    /// <summary>Teklak, saguaren botoiak, mandoaren botoiak, makilak, gatiluak edo gurpila eutsi denbora batez; aurretik/ondoren egoera.</summary>
    public sealed class EutsiLana : QaLana
    {
        public Key[] Teklak = Array.Empty<Key>();
        public MouseButton[] SaguBotoiak = Array.Empty<MouseButton>();
        public GamepadButton[] MandoBotoiak = Array.Empty<GamepadButton>();
        public Vector2? EzkerMakila;
        public Vector2? EskuinMakila;
        public float? EzkerGatilua;
        public float? EskuinGatilua;
        public float Gurpila;
        public float Iraupena = 0.12f;
        public Action Lagina;
        public Func<object> Neurketa;
        private bool _hasita;
        private object _aurretik;

        public override bool Urratsa(float t)
        {
            if (!_hasita)
            {
                _hasita = true;
                _aurretik = QaEgoera.Laburpena();
                foreach (Key k in Teklak)
                {
                    QaSarrera.Tekla(k, true);
                }

                foreach (MouseButton b in SaguBotoiak)
                {
                    QaSarrera.SaguBotoia(b, true);
                }

                foreach (GamepadButton b in MandoBotoiak)
                {
                    QaSarrera.MandoBotoia(b, true);
                }

                if (EzkerMakila.HasValue || EskuinMakila.HasValue)
                {
                    QaSarrera.Makilak(EzkerMakila, EskuinMakila);
                }

                if (EzkerGatilua.HasValue || EskuinGatilua.HasValue)
                {
                    QaSarrera.Gatiluak(EzkerGatilua, EskuinGatilua);
                }

                if (Gurpila != 0f)
                {
                    QaSarrera.Gurpila(Gurpila);
                }
            }

            Lagina?.Invoke();
            return t >= Iraupena;
        }

        public override void Garbitu()
        {
            foreach (Key k in Teklak)
            {
                QaSarrera.Tekla(k, false);
            }

            foreach (MouseButton b in SaguBotoiak)
            {
                QaSarrera.SaguBotoia(b, false);
            }

            foreach (GamepadButton b in MandoBotoiak)
            {
                QaSarrera.MandoBotoia(b, false);
            }

            if (EzkerMakila.HasValue || EskuinMakila.HasValue)
            {
                QaSarrera.Makilak(EzkerMakila.HasValue ? Vector2.zero : (Vector2?)null, EskuinMakila.HasValue ? Vector2.zero : (Vector2?)null);
            }

            if (EzkerGatilua.HasValue || EskuinGatilua.HasValue)
            {
                QaSarrera.Gatiluak(EzkerGatilua.HasValue ? 0f : (float?)null, EskuinGatilua.HasValue ? 0f : (float?)null);
            }
        }

        public override object Amaiera(bool muga) =>
            new { lana = Izena, iraupena = Iraupena, aurretik = _aurretik, ondoren = QaEgoera.Laburpena(), neurketa = Neurketa?.Invoke(), denboraMuga = muga };
    }

    /// <summary>
    /// Kamera biratu saguaren deltarekin (yaw eta pitch erlatiboak, graduak). Lehenik begizta irekian, jokoaren irabazi ezagunarekin
    /// (0,1 × Sentikortasuna gradu delta-unitateko); gero neurtu eta, behar bada, zuzendu (gehienez 3 aldiz). Aukeran, kamera geometria
    /// zeharkatzen duen fotograma bakoitzean (QaEgoera.KameraZeharkatzea).
    /// </summary>
    public sealed class BiraketaLana : QaLana
    {
        public float Yaw;
        public float Pitch;
        public float Iraupena = 0.5f;
        public bool KameraEgiaztatu;
        private bool _hasita;
        private float _yaw0;
        private float _pitch0;
        private float _bidalitaYaw;
        private float _bidalitaPitch;
        private int _egonkor;
        private int _zuzenketak;
        private float? _planErroreYaw;
        private float? _planErrorePitch;
        private readonly List<string> _zeharkatzeak = new List<string>();

        public override bool Urratsa(float t)
        {
            EsploratzaileKontrola j = JokalariaBehar();
            if (!_hasita)
            {
                _hasita = true;
                _yaw0 = j.BegiradaYaw;
                _pitch0 = j.BegiradaPitch;
            }

            if (KameraEgiaztatu)
            {
                string z = QaEgoera.KameraZeharkatzea(j);
                if (z != null && (_zeharkatzeak.Count == 0 || _zeharkatzeak[_zeharkatzeak.Count - 1] != z))
                {
                    _zeharkatzeak.Add($"yaw {j.BegiradaYaw:0} pitch {j.BegiradaPitch:0}: {z}");
                }
            }

            float k = QaEgoera.SaguGraduak;
            float zatia = Iraupena <= 0f ? 1f : Mathf.Clamp01(t / Iraupena);
            float nahiYaw = Yaw * zatia;
            float nahiPitch = Pitch * zatia;
            if (!Mathf.Approximately(nahiYaw, _bidalitaYaw) || !Mathf.Approximately(nahiPitch, _bidalitaPitch))
            {
                QaSarrera.SaguDelta(new Vector2((nahiYaw - _bidalitaYaw) / k, (nahiPitch - _bidalitaPitch) / k));
                _bidalitaYaw = nahiYaw;
                _bidalitaPitch = nahiPitch;
                _egonkor = 0;
                return false;
            }

            if (++_egonkor < 3)
            {
                return false;
            }

            float eYaw = Mathf.DeltaAngle(j.BegiradaYaw, _yaw0 + Yaw);
            float ePitch = Mathf.Clamp(_pitch0 + Pitch, -85f, 85f) - j.BegiradaPitch;
            _planErroreYaw ??= eYaw;
            _planErrorePitch ??= ePitch;
            if ((Mathf.Abs(eYaw) > 0.5f || Mathf.Abs(ePitch) > 0.5f) && _zuzenketak < 3)
            {
                _zuzenketak++;
                QaSarrera.SaguDelta(new Vector2(eYaw / k, ePitch / k));
                _egonkor = 0;
                return false;
            }

            return true;
        }

        public override object Amaiera(bool muga)
        {
            EsploratzaileKontrola j = QaEgoera.Jokalaria();
            return new
            {
                lana = Izena,
                eskatutakoYaw = Yaw,
                eskatutakoPitch = Pitch,
                yaw0 = QaEgoera.R(_yaw0, 1),
                yaw1 = j != null ? QaEgoera.R(j.BegiradaYaw, 1) : 0f,
                lortutakoYaw = j != null ? QaEgoera.R(Mathf.DeltaAngle(_yaw0, j.BegiradaYaw), 1) : 0f,
                pitch0 = QaEgoera.R(_pitch0, 1),
                pitch1 = j != null ? QaEgoera.R(j.BegiradaPitch, 1) : 0f,
                lortutakoPitch = j != null ? QaEgoera.R(j.BegiradaPitch - _pitch0, 1) : 0f,
                planarenErroreaYaw = QaEgoera.R(_planErroreYaw ?? 0f, 2),
                planarenErroreaPitch = QaEgoera.R(_planErrorePitch ?? 0f, 2),
                zuzenketak = _zuzenketak,
                zeharkatzeak = _zeharkatzeak.ToArray(),
                denboraMuga = muga,
            };
        }
    }

    /// <summary>
    /// Helburu batera oinez, SARRERA BIDEZ bakarrik: NavMesh-eko izkinak, saguarekin biratu eta W (eta aukeran Shift) eutsi.
    /// Trabatuta (1,2 s-an 0,3 m baino gutxiago): jauzi, eta bigarrenetik aurrera alboko urrats bat. 6 traba: utzi.
    /// </summary>
    public sealed class IbilbideLana : QaLana
    {
        public Vector3 Helburua;
        public float Erradioa = 0.8f;
        /// <summary>Altuera-diferentzia onargarria (m): maila anitzeko helburuetan (pasabideak) beheko solairua ez da "iritsita".</summary>
        public float AltueraTartea = 1.2f;
        public bool Korrika;
        public Func<bool> Iritsita;
        public string HelburuIzena;
        private Vector3[] _bidea;
        private int _i;
        private Vector3 _hasiera;
        private Vector3 _aurrekoa;
        private Vector3 _egiaztapenPos;
        private float _egiaztapenT;
        private float _ibilitakoa;
        private float _albokoaAmaiera;
        private Key _albokoa;
        private int _trabak;
        private bool _jauzia;
        private bool _iritsi;

        public override bool Urratsa(float t)
        {
            EsploratzaileKontrola j = JokalariaBehar();
            Vector3 p = j.transform.position;
            if (_bidea == null)
            {
                _bidea = QaEgoera.BideaKalkulatu(p, Helburua);
                _hasiera = _aurrekoa = _egiaztapenPos = p;
                _egiaztapenT = t;
            }

            _ibilitakoa += Lau(p - _aurrekoa).magnitude;
            _aurrekoa = p;
            if (_jauzia)
            {
                QaSarrera.Tekla(QaKontrolak.Jauzi, false);
                _jauzia = false;
            }

            if (_albokoaAmaiera > 0f && t > _albokoaAmaiera)
            {
                QaSarrera.Tekla(_albokoa, false);
                _albokoaAmaiera = 0f;
            }

            if (Iritsita != null ? Iritsita() : Lau(Helburua - p).magnitude < Erradioa && Mathf.Abs(Helburua.y - p.y) < AltueraTartea)
            {
                _iritsi = true;
                return true;
            }

            while (_i < _bidea.Length - 1 && Lau(_bidea[_i] - p).magnitude < 0.7f)
            {
                _i++;
            }

            Vector3 norabidea = Lau(_bidea[_i] - p);
            if (norabidea.sqrMagnitude < 1e-4f)
            {
                norabidea = Lau(Helburua - p);
            }

            float errorea = Mathf.DeltaAngle(j.BegiradaYaw, Mathf.Atan2(norabidea.x, norabidea.z) * Mathf.Rad2Deg);
            float gehienez = 300f * Time.unscaledDeltaTime;
            QaSarrera.SaguDelta(new Vector2(Mathf.Clamp(errorea * 0.6f, -gehienez, gehienez) / QaEgoera.SaguGraduak, 0f));
            bool aurrera = Mathf.Abs(errorea) < 35f;
            QaSarrera.Tekla(QaKontrolak.Aurrera, aurrera);
            QaSarrera.Tekla(QaKontrolak.Korrika, aurrera && Korrika);
            if (t - _egiaztapenT > 1.2f)
            {
                if (aurrera && (p - _egiaztapenPos).magnitude < 0.3f)
                {
                    _trabak++;
                    QaSarrera.Tekla(QaKontrolak.Jauzi, true);
                    _jauzia = true;
                    if (_trabak >= 2)
                    {
                        _albokoa = _trabak % 2 == 0 ? QaKontrolak.Eskuina : QaKontrolak.Ezkerra;
                        QaSarrera.Tekla(_albokoa, true);
                        _albokoaAmaiera = t + 0.4f;
                    }
                }

                _egiaztapenPos = p;
                _egiaztapenT = t;
            }

            return _trabak >= 6;
        }

        public override void Garbitu()
        {
            QaSarrera.Tekla(QaKontrolak.Aurrera, false);
            QaSarrera.Tekla(QaKontrolak.Korrika, false);
            QaSarrera.Tekla(QaKontrolak.Jauzi, false);
            QaSarrera.Tekla(QaKontrolak.Ezkerra, false);
            QaSarrera.Tekla(QaKontrolak.Eskuina, false);
        }

        public override object Amaiera(bool muga)
        {
            EsploratzaileKontrola j = QaEgoera.Jokalaria();
            Vector3 p = j != null ? j.transform.position : _hasiera;
            return new
            {
                lana = Izena,
                helburua = HelburuIzena ?? string.Join(", ", QaEgoera.V(Helburua)),
                iritsita = _iritsi,
                hasiera = QaEgoera.V(_hasiera),
                amaiera = QaEgoera.V(p),
                distantziaFinala = QaEgoera.R(Lau(Helburua - p).magnitude),
                altueraErrorea = QaEgoera.R(p.y - Helburua.y),
                ibilitakoa = QaEgoera.R(_ibilitakoa),
                bidePuntuak = _bidea?.Length ?? 0,
                bideMota = (_bidea?.Length ?? 0) > 1 ? "NavMesh" : "zuzena (NavMesh bide osorik ez)",
                trabak = _trabak,
                denboraMuga = muga,
            };
        }
    }

    /// <summary>
    /// Etsai ikusgai hurbilenari tiro egin SARRERA BIDEZ: saguaren eskuina eutsi (apuntatu), kamera saguaren deltarekin jomugara
    /// (erroreak 1° baino gutxiago 3 fotogramaz, edo 3 s), ezkerra fotograma batez (tiro), eta TiroEginda ebentua itxaron.
    /// Etsaiaren bizitza eta kolpeak diagnostiko gisa irakurtzen dira (ez da kalterik eragiten zuzenean).
    /// </summary>
    public sealed class TiroLana : QaLana
    {
        public int Tiroak = 1;
        public float Distantzia = 25f;
        private Etsaia _etsaia;
        private Collider _zona;
        private int _fasea;
        private float _faseT;
        private int _egonkor;
        private int _egindakoak;
        private int _tiroKopurua0;
        private int _munizioa0 = -1;
        private int _kolpeak0;
        private float _bizitza0;
        private float _errorea = 180f;
        private readonly List<string> _tiroak = new List<string>();
        private string _arrazoia;

        public override bool Urratsa(float t)
        {
            EsploratzaileKontrola j = JokalariaBehar();
            JokalariArma arma = UnityEngine.Object.FindAnyObjectByType<JokalariArma>();
            Camera kamera = j.Kamera;
            if (arma == null || kamera == null)
            {
                _arrazoia = "armarik edo kamerarik ez";
                return true;
            }

            QaEgoera.Harpidetu();
            switch (_fasea)
            {
                case 0:
                    if (!QaEgoera.EtsaiHurbilena(Distantzia, out _etsaia, out _zona))
                    {
                        _arrazoia = $"ez dago etsai bizi ikusgairik {Distantzia} m-ra";
                        return true;
                    }

                    _munizioa0 = arma.UnekoLogika.Kargadorean;
                    _kolpeak0 = _etsaia.Kolpeak;
                    _bizitza0 = _etsaia.Bizitza != null ? _etsaia.Bizitza.Unekoa : -1f;
                    QaSarrera.SaguBotoia(MouseButton.Right, true);
                    _fasea = 1;
                    _faseT = t;
                    return false;
                case 1:
                    if (_etsaia == null || !_etsaia.Bizirik || _zona == null)
                    {
                        _arrazoia = "helburua hil da edo desagertu";
                        return true;
                    }

                    Vector3 d = _zona.bounds.center - kamera.transform.position;
                    _errorea = Vector3.Angle(kamera.transform.forward, d);
                    float eYaw = Mathf.DeltaAngle(j.BegiradaYaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                    float ePitch = Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg - j.BegiradaPitch;
                    float gehienez = 200f * Time.unscaledDeltaTime;
                    QaSarrera.SaguDelta(new Vector2(Mathf.Clamp(eYaw * 0.6f, -gehienez, gehienez), Mathf.Clamp(ePitch * 0.6f, -gehienez, gehienez)) / QaEgoera.SaguGraduak);
                    _egonkor = _errorea < 1f ? _egonkor + 1 : 0;
                    if (_egonkor >= 3 || t - _faseT > 3f)
                    {
                        _fasea = 2;
                    }

                    return false;
                case 2:
                    _tiroKopurua0 = QaEgoera.Kopurua("tiroa");
                    QaSarrera.SaguBotoia(MouseButton.Left, true);
                    _fasea = 3;
                    _faseT = t;
                    return false;
                default:
                    QaSarrera.SaguBotoia(MouseButton.Left, false);
                    bool tiroa = QaEgoera.Kopurua("tiroa") > _tiroKopurua0;
                    if (!tiroa && t - _faseT < 0.8f)
                    {
                        return false;
                    }

                    QaEgoera.Gertaera g = tiroa ? QaEgoera.Azkena("tiroa") : null;
                    _tiroak.Add(g != null ? $"{(g.Ondo ? "JO" : "HUTS")} {g.Xehetasuna} (apuntatze-errorea {_errorea:0.0}°)" : "tiroa ez da erregistratu (kadentzia, kargadorea hutsik edo birkargatzen?)");
                    _egindakoak++;
                    if (_egindakoak >= Tiroak)
                    {
                        return true;
                    }

                    _fasea = 1;
                    _faseT = t;
                    _egonkor = 0;
                    return false;
            }
        }

        public override void Garbitu()
        {
            QaSarrera.SaguBotoia(MouseButton.Left, false);
            QaSarrera.SaguBotoia(MouseButton.Right, false);
        }

        public override object Amaiera(bool muga)
        {
            JokalariArma arma = UnityEngine.Object.FindAnyObjectByType<JokalariArma>();
            return new
            {
                lana = Izena,
                arrazoia = _arrazoia,
                helburua = _etsaia != null ? QaEgoera.Bidea(_etsaia.transform) : null,
                munizioaAurretik = _munizioa0,
                munizioaOndoren = arma != null ? arma.UnekoLogika.Kargadorean : -1,
                tiroak = _tiroak.ToArray(),
                diagnostikoa = _etsaia == null ? null : new
                {
                    kolpeakAurretik = _kolpeak0,
                    kolpeakOndoren = _etsaia.Kolpeak,
                    bizitzaAurretik = QaEgoera.R(_bizitza0, 1),
                    bizitzaOndoren = _etsaia.Bizitza != null ? QaEgoera.R(_etsaia.Bizitza.Unekoa, 1) : -1f,
                    bizirik = _etsaia.Bizirik,
                },
                denboraMuga = muga,
            };
        }
    }
}
