using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Zone32BossController : MonoBehaviour
{
    public enum BattleState { Intro, AttackWave, GhostPhase, RecoveryPhase, Purification, Victory, Defeat, Finished }
    [SerializeField] private Zone32PlayerSetup _playerSetup;
    [SerializeField] private IvyBossWaveController _waves;
    [SerializeField] private Zone32EndingController _endings;
    [SerializeField] private Zone32AudioDirector _audio;
    [SerializeField] private PurificationUI _ui;
    [SerializeField] private Camera _camera;
    [SerializeField] private Canvas _lanternHud;
    [SerializeField] private PauseMenu _pauseMenu;
    [SerializeField] private float _invulnerabilitySeconds = 0.5f;
    [SerializeField] private float _ghostPhasePreparationSeconds = 2.5f;
    [SerializeField] private float _purificationPerGhost = 10f;
    [SerializeField] private bool _skipIntro;
    private readonly HashSet<IvyBossProjectile> _projectiles = new HashSet<IvyBossProjectile>();
    private readonly HashSet<PurifiableGhost> _ghosts = new HashSet<PurifiableGhost>();
    private readonly HashSet<LightFragmentPickup> _fragments = new HashSet<LightFragmentPickup>();
    private BattleState _state = BattleState.Intro;
    private float _nextHit;
    private bool _terminal;
    private Coroutine _battle;
    private float _purification;
    private int _cycleIndex;
    private int _ragePhase;
    private Coroutine _shake;
    private Vector3 _shakeOrigin;
    private bool _recognitionShown;
    private bool _victorySlowMotion;
    private Zone32VisualEffects _effects;
    public Zone32VisualEffects Effects => _effects;
    [SerializeField] private float _spiritShotInterval = 2.2f;
    [SerializeField] private float _spiritShotWarning = 0.5f;
    public BattleState State => _state;
    public float Purification => _purification;
    public bool IsCombatActive => !_terminal && _purification < 100f && (_state == BattleState.AttackWave || _state == BattleState.GhostPhase || _state == BattleState.RecoveryPhase || _state == BattleState.Purification);
    public Vector2 PlayerPosition => _playerSetup.Player.transform.position;
    public Zone32PlayerSetup PlayerSetup => _playerSetup;
    public Zone32AudioDirector Audio => _audio;
    public int ProjectilesRemaining => _projectiles.Count;

    private IEnumerator Start()
    {
        Time.timeScale = 1f;
        _ui.Build();
        _endings.Build();
        _effects = GetComponent<Zone32VisualEffects>();
        if (_effects == null)
            _effects = gameObject.AddComponent<Zone32VisualEffects>();
        _effects.Initialize(_endings.PurifiedRenderer);
        _playerSetup.Prepare();
        yield return null;
        _playerSetup.Prepare();
        _playerSetup.Energy.OnEnergyChanged += OnEnergyChanged;
        _ui.SetPurification(0);
        _waves.SetPhase(0);
        _ui.SetPhase("Face Ivy");
        _audio.PlayBoss();
        if (!_skipIntro)
            yield return _endings.Intro();
        else
            yield return _endings.Fade(1f, 0f, 0.4f);
        _playerSetup.SetCombat(true);
        _battle = StartCoroutine(Battle());
    }

    private IEnumerator Battle()
    {
        while (!_terminal && _purification < 100f)
        {
            _state = BattleState.AttackWave;
            IvyBossWaveController.Wave wave = _waves.GetWave(_cycleIndex);
            _ui.SetGhostTimer(-1f);
            _ui.SetPhase("DARK MAGIC  |  Dodge with WASD");
            yield return new WaitForSeconds(0.7f);
            yield return _waves.Attack(this, _cycleIndex);
            if (_terminal)
                yield break;

            _state = BattleState.GhostPhase;
            float ghostTime = _ghostPhasePreparationSeconds + _waves.SpawnGhosts(this, _cycleIndex);
            _ui.SetGhostTimer(ghostTime);
            float nextShot = _spiritShotInterval;
            bool shotWarned = false;
            while (!_terminal && _purification < 100f && _ghosts.Count > 0 && ghostTime > 0f)
            {
                ghostTime -= Time.deltaTime;
                _ui.SetPhase("SPIRIT PHASE  |  Hold LMB to purify the spirits");
                _ui.SetGhostTimer(Mathf.Max(0f, ghostTime));
                if (_cycleIndex >= 2 && ghostTime > 0.65f)
                {
                    nextShot -= Time.deltaTime;
                    if (!shotWarned && nextShot <= _spiritShotWarning)
                    {
                        shotWarned = true;
                        _waves.PrepareSpiritShot(this);
                    }
                    if (nextShot <= 0f)
                    {
                        _waves.SetWarning(false);
                        _waves.SpiritShot(this, _cycleIndex);
                        nextShot = Mathf.Max(1.8f, _spiritShotInterval - (_cycleIndex - 2) * 0.15f);
                        shotWarned = false;
                    }
                }
                yield return null;
            }
            if (_terminal)
                yield break;

            _waves.SetWarning(false);
            if (_purification >= 100f)
            {
                _ui.SetGhostTimer(-1f);
                Victory();
                yield break;
            }
            _waves.ClearProjectiles();
            _projectiles.Clear();
            if (_ghosts.Count > 0)
            {
                List<PurifiableGhost> remaining = new List<PurifiableGhost>(_ghosts);
                for (int i = 0; i < remaining.Count; i++)
                    if (remaining[i] != null)
                        remaining[i].Expire();
                yield return null;
            }
            if (_terminal)
                yield break;

            _state = BattleState.RecoveryPhase;
            _ui.SetGhostTimer(-1f);
            if (_fragments.Count > 0)
            {
                while (!_terminal && _fragments.Count > 0)
                {
                    _ui.SetPhase("RECOVER LIGHT  |  Gather the golden flames");
                    yield return null;
                }
            }
            if (_terminal)
                yield break;

            _state = BattleState.Purification;
            _ui.SetPhase("PURIFICATION  |  " + Mathf.CeilToInt(100f - _purification) + "% corruption remaining");
            _ui.SetGhostTimer(-1f);
            if (_purification >= 100f)
            {
                Victory();
                yield break;
            }

            _cycleIndex++;
            yield return new WaitForSeconds(Mathf.Max(0.35f, wave.Interval * 0.35f));
        }
    }

    public void RegisterProjectile(IvyBossProjectile projectile) => _projectiles.Add(projectile);
    public void ProjectileFinished(IvyBossProjectile projectile) => _projectiles.Remove(projectile);
    public void RegisterGhost(PurifiableGhost ghost) => _ghosts.Add(ghost);

    public void HitPlayer(float amount)
    {
        if (!IsCombatActive || Time.time < _nextHit)
            return;
        _nextHit = Time.time + _invulnerabilitySeconds;
        _ui.Feedback(PlayerPosition, -amount, _camera);
        _audio.PlayHit();
        _playerSetup.FlashDamage();
        _playerSetup.Energy.ApplyDamage(amount);
    }

    public void GhostPurified(PurifiableGhost ghost, Vector2 position, float recharge)
    {
        if (!IsCombatActive || !_ghosts.Remove(ghost))
            return;
        _purification = Mathf.Min(100f, _purification + _purificationPerGhost);
        _ui.SetPurification(Mathf.RoundToInt(_purification));
        if (_effects != null)
            _effects.SetForestPurification(_purification);
        UpdateRage();
        if (_purification < 100f)
            _fragments.Add(_waves.SpawnFragment(this, position, recharge));
        _audio.PlayPurification();
    }

    public void GhostExpired(PurifiableGhost ghost, float amount, Vector2 position)
    {
        if (!IsCombatActive || !_ghosts.Remove(ghost) || _purification >= 100f)
            return;
        _ui.Feedback(PlayerPosition, -amount, _camera);
        _audio.PlayHit();
        _playerSetup.FlashDamage();
        _playerSetup.Energy.ApplyDamage(amount);
    }

    public void FragmentCollected(LightFragmentPickup fragment, float amount)
    {
        if (!IsCombatActive || !_fragments.Remove(fragment))
            return;
        float before = _playerSetup.Energy.CurrentEnergy;
        _playerSetup.Energy.Recharge(amount);
        float gain = _playerSetup.Energy.CurrentEnergy - before;
        if (gain > 0f)
            _ui.Feedback(PlayerPosition, gain, _camera);
        _audio.PlayCollect();
        if (_effects != null)
            _effects.CollectLight(fragment.transform.position, _playerSetup.Aim.CurrentOrigin != null ? _playerSetup.Aim.CurrentOrigin : _playerSetup.Player.transform);
    }

    public void ShowAttack(string attack)
    {
        if (IsCombatActive)
            _ui.SetPhase(attack);
    }

    private void UpdateRage()
    {
        int phase = _purification >= 75f ? 3 : _purification >= 50f ? 2 : _purification >= 25f ? 1 : 0;
        if (phase > _ragePhase)
        {
            _ragePhase = phase;
            _waves.SetPhase(phase);
            ShakeCamera(0.11f + phase * 0.035f, 0.36f);
            if (phase == 1)
                _ui.ShowIvyLine("Stop... Your light burns!");
            else if (phase == 2)
                _ui.ShowIvyLine("Why won't you leave me alone?!");
            else
                _ui.ShowIvyLine("I can't... I can't remember...");
        }
        if (!_recognitionShown && _purification >= 90f && _purification < 100f)
        {
            _recognitionShown = true;
            _ui.ShowIvyLine("Phoebe...? Is that you?");
        }
        if (_purification >= 100f)
            _ui.ShowIvyLine("...Phoebe.");
    }

    public void ShakeCamera(float strength, float duration)
    {
        if (_camera == null || _terminal)
            return;
        StopShake();
        _shakeOrigin = _camera.transform.position;
        _shake = StartCoroutine(ShakeRoutine(strength, duration));
    }

    private IEnumerator ShakeRoutine(float strength, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration && !_terminal)
        {
            if (Time.deltaTime <= 0f)
            {
                yield return null;
                continue;
            }
            elapsed += Time.deltaTime;
            Vector2 offset = Random.insideUnitCircle * strength * (1f - Mathf.Clamp01(elapsed / duration));
            _camera.transform.position = _shakeOrigin + (Vector3)offset;
            yield return null;
        }
        _camera.transform.position = _shakeOrigin;
        _shake = null;
    }

    private void StopShake()
    {
        if (_shake == null)
            return;
        StopCoroutine(_shake);
        if (_camera != null)
            _camera.transform.position = _shakeOrigin;
        _shake = null;
    }

    private void OnEnergyChanged(float current, float maximum)
    {
        if (!IsCombatActive || _purification >= 100f)
            return;
        _audio.SetLowLantern(current, maximum);
        if (current > 0f && current < 0.001f)
            _playerSetup.Energy.ApplyDamage(current);
        else if (current <= 0f)
            Defeat();
    }

    private void EndCombat(BattleState next)
    {
        _terminal = true;
        StopShake();
        _state = next;
        _playerSetup.Lock();
        _audio.EndBattleAudio(next == BattleState.Defeat);
        _waves.Clear(next == BattleState.Victory);
        _projectiles.Clear();
        _ghosts.Clear();
        _fragments.Clear();
        if (_pauseMenu != null)
        {
            _pauseMenu.ResumeGame();
            _pauseMenu.enabled = false;
        }
        if (_lanternHud != null && next != BattleState.Defeat)
            _lanternHud.enabled = false;
    }

    private void Victory()
    {
        if (_terminal)
            return;
        EndCombat(BattleState.Victory);
        StartCoroutine(VictoryRoutine());
    }

    private IEnumerator VictoryRoutine()
    {
        _ui.SetPhase("Ivy is free");
        _waves.DissolveAura();
        _victorySlowMotion = true;
        Time.timeScale = 0.28f;
        yield return new WaitForSecondsRealtime(0.85f);
        Time.timeScale = 1f;
        _victorySlowMotion = false;
        yield return _endings.TransformIvy();
        _playerSetup.AllowApproach();
        _ui.SetPhase("Approach Ivy");
        yield return new WaitUntil(() => Vector2.Distance(PlayerPosition, _endings.IvyPosition) <= 1.4f);
        _ui.Hide();
        yield return _endings.Good();
        _state = BattleState.Finished;
    }

    private void Defeat()
    {
        if (_terminal)
            return;
        _playerSetup.BeginExtinguish();
        EndCombat(BattleState.Defeat);
        if (_battle != null)
            StopCoroutine(_battle);
        _ui.SetGhostTimer(-1f);
        _ui.SetPhase("LIGHT LOST  |  The lantern has gone out");
        StartCoroutine(DefeatRoutine());
    }

    private IEnumerator DefeatRoutine()
    {
        yield return _playerSetup.FadeLantern(0.85f);
        yield return new WaitForSecondsRealtime(0.85f);
        if (_lanternHud != null)
            _lanternHud.enabled = false;
        _ui.Hide();
        yield return _endings.Bad();
        _state = BattleState.Finished;
    }

    private void OnDestroy()
    {
        if (_victorySlowMotion)
            Time.timeScale = 1f;
        StopShake();
        if (_playerSetup != null && _playerSetup.Energy != null)
            _playerSetup.Energy.OnEnergyChanged -= OnEnergyChanged;
    }
}
