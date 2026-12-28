using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace TheHunt.Gameplay
{
    public enum BoatSystem { Hull, Propulsion, Steering, Supplies, LaunchRig }
    public enum BoatPartState { Missing, Damaged, Installed, Secured }
    public enum HuntEvidenceType { Footprints, MissingMaterials, FreshDamage, WitnessReport, HiddenCache }

    [Serializable] public sealed class BoatSystemState
    {
        public BoatSystem system;
        public BoatPartState state;
        [Min(1)] public int requiredMaterials = 1;
        public int installedMaterials;
        public int integrity = 100;
        public bool isSecured;
    }
    [Serializable] public sealed class HuntEvidence
    {
        public string title;
        [TextArea] public string description;
        public HuntEvidenceType type;
        public Vector3 worldPosition;
        public float discoveredAt;
        public bool isPublic;
    }

    /// <summary>Host/server-authoritative match state. Invoke state changes on the host only.</summary>
    public sealed class BoatExtractionMatch : MonoBehaviour
    {
        public const float MatchLength = 1080f;
        [SerializeField] private HuntMatchPhase phase = HuntMatchPhase.Lobby;
        [SerializeField] private float timeRemaining = MatchLength;
        [SerializeField] private List<HuntParticipant> participants = new List<HuntParticipant>();
        [SerializeField] private List<BoatSystemState> systems = new List<BoatSystemState>();
        [SerializeField] private List<HuntEvidence> evidence = new List<HuntEvidence>();
        [SerializeField] private int[] inventory;
        [SerializeField] private HuntWinSide winner;
        [SerializeField] private string result;
        public UnityEvent onStateChanged = new UnityEvent();
        public UnityEvent onBoatReady = new UnityEvent();
        public UnityEvent onMatchEnded = new UnityEvent();
        public HuntMatchPhase Phase => phase;
        public float TimeRemaining => timeRemaining;
        public HuntWinSide Winner => winner;
        public string Result => result;
        public IReadOnlyList<HuntParticipant> Participants => participants;
        public IReadOnlyList<BoatSystemState> Systems => systems;
        public IReadOnlyList<HuntEvidence> Evidence => evidence;
        public bool BoatReady => systems.Count == 5 && systems.All(s => s.state == BoatPartState.Secured);

        private void Awake() { EnsureSystems(); }
        private void Update()
        {
            if (phase != HuntMatchPhase.Active && phase != HuntMatchPhase.Extraction) return;
            timeRemaining -= Time.deltaTime;
            if (timeRemaining <= 0f) End(HuntWinSide.Wolves, "Dawn arrived before the boat could escape.");
        }
        public bool RegisterParticipant(string displayName, bool isHuman, Transform actor = null)
        {
            if (phase != HuntMatchPhase.Lobby || participants.Count >= 10 || string.IsNullOrWhiteSpace(displayName) ||
                participants.Any(p => string.Equals(p.displayName, displayName, StringComparison.OrdinalIgnoreCase))) return false;
            participants.Add(new HuntParticipant(displayName, isHuman, actor)); return true;
        }
        public bool StartMatch()
        {
            if (phase != HuntMatchPhase.Lobby || participants.Count < 8 || participants.Count > 10) return false;
            var order = Enumerable.Range(0, participants.Count).OrderBy(_ => UnityEngine.Random.value).ToList();
            foreach (var p in participants) { p.role = HuntRole.Villager; p.isAlive = true; p.hasEscaped = false; }
            participants[order[0]].role = HuntRole.StalkerWolf; participants[order[1]].role = HuntRole.SaboteurWolf;
            HuntRole[] roles = { HuntRole.Blacksmith, HuntRole.Scout, HuntRole.Herbalist, HuntRole.Watchman, HuntRole.Investigator };
            for (int i = 0; i < roles.Length && i + 2 < order.Count; i++) participants[order[i + 2]].role = roles[i];
            inventory = new int[participants.Count];
            foreach (var s in systems) { s.state = BoatPartState.Missing; s.installedMaterials = 0; s.integrity = 100; s.isSecured = false; }
            evidence.Clear(); timeRemaining = MatchLength; winner = HuntWinSide.None; result = "";
            phase = HuntMatchPhase.Active; onStateChanged.Invoke(); return true;
        }
        public bool IsWolf(int i) => Valid(i) && (participants[i].role == HuntRole.StalkerWolf || participants[i].role == HuntRole.SaboteurWolf);
        public bool IsAlive(int i) => Valid(i) && participants[i].isAlive;
        public int GetMaterialCount(int i) => inventory != null && Valid(i) ? inventory[i] : 0;
        public bool CollectMaterial(int player, int amount = 1)
        {
            if (!CanAct(player) || amount < 1) return false;
            inventory[player] += amount; onStateChanged.Invoke(); return true;
        }
        public bool InstallMaterial(int player, BoatSystem system)
        {
            if (!CanAct(player) || IsWolf(player) || inventory[player] <= 0) return false;
            var s = Find(system);
            if (s == null || s.state == BoatPartState.Secured || s.installedMaterials >= s.requiredMaterials || s.integrity <= 0) return false;
            inventory[player]--; s.installedMaterials++;
            s.state = s.installedMaterials >= s.requiredMaterials ? BoatPartState.Installed : BoatPartState.Damaged;
            onStateChanged.Invoke(); return true;
        }
        public bool SecureSystem(int player, BoatSystem system)
        {
            if (!CanAct(player) || IsWolf(player)) return false;
            var s = Find(system);
            if (s == null || s.installedMaterials < s.requiredMaterials || s.integrity <= 0) return false;
            s.state = BoatPartState.Secured; s.isSecured = true;
            if (BoatReady) { phase = HuntMatchPhase.Extraction; onBoatReady.Invoke(); }
            onStateChanged.Invoke(); return true;
        }
        public bool Sabotage(int player, BoatSystem system, bool removePart)
        {
            if (!CanAct(player) || !IsWolf(player)) return false;
            var s = Find(system); if (s == null || s.installedMaterials == 0) return false;
            if (removePart) { s.installedMaterials = Mathf.Max(0, s.installedMaterials - 1); s.state = s.installedMaterials == 0 ? BoatPartState.Missing : BoatPartState.Damaged; }
            else { s.integrity = Mathf.Max(0, s.integrity - 35); s.state = BoatPartState.Damaged; }
            s.isSecured = false;
            if (phase == HuntMatchPhase.Extraction) phase = HuntMatchPhase.Active;
            AddEvidence(HuntEvidenceType.FreshDamage, "Fresh damage at the " + system,
                "Something has recently been tampered with. The damage does not identify who did it.", Vector3.zero, false);
            onStateChanged.Invoke(); return true;
        }
        public bool HideMaterials(int player, int amount)
        {
            if (!CanAct(player) || !IsWolf(player) || amount <= 0 || inventory[player] < amount) return false;
            inventory[player] -= amount;
            AddEvidence(HuntEvidenceType.HiddenCache, "A hidden bundle of supplies",
                "Materials have been concealed instead of delivered to the boat.", participants[player].actor ? participants[player].actor.position : Vector3.zero, false);
            onStateChanged.Invoke(); return true;
        }
        public bool DiscoverEvidence(int player, int index)
        {
            if (!CanAct(player) || index < 0 || index >= evidence.Count) return false;
            evidence[index].isPublic = true; onStateChanged.Invoke(); return true;
        }
        public void AddEvidence(HuntEvidenceType type, string title, string description, Vector3 position, bool isPublic)
        {
            evidence.Add(new HuntEvidence { type=type, title=title, description=description, worldPosition=position, discoveredAt=Time.time, isPublic=isPublic });
            onStateChanged.Invoke();
        }
        public bool Escape(int player)
        {
            if (phase != HuntMatchPhase.Extraction || !CanAct(player) || IsWolf(player)) return false;
            participants[player].hasEscaped = true;
            if (participants.Where((p,i)=>p.isAlive && !IsWolf(i)).All(p=>p.hasEscaped))
                End(HuntWinSide.Villagers, "The surviving villagers escaped by river.");
            else onStateChanged.Invoke();
            return true;
        }
        public bool Eliminate(int wolf, int victim)
        {
            if (phase != HuntMatchPhase.Active || !IsWolf(wolf) || !CanAct(victim) || IsWolf(victim)) return false;
            participants[victim].isAlive=false; CheckWolfParity(); onStateChanged.Invoke(); return true;
        }
        public bool CallMeeting(int caller, int bodyIndex)
        {
            if (phase != HuntMatchPhase.Active || !CanAct(caller) || !Valid(bodyIndex) || participants[bodyIndex].isAlive) return false;
            phase=HuntMatchPhase.EmergencyMeeting;
            foreach(var p in participants){p.hasVoted=false;p.voteTarget=-1;}
            onStateChanged.Invoke(); return true;
        }
        public bool Vote(int voter, int target)
        {
            if (phase!=HuntMatchPhase.EmergencyMeeting || !CanAct(voter) || target < -1 || target >= participants.Count ||
                target==voter || (target>=0 && !participants[target].isAlive) || participants[voter].hasVoted) return false;
            participants[voter].hasVoted=true; participants[voter].voteTarget=target;
            if(participants.Where(p=>p.isAlive).All(p=>p.hasVoted))
            {
                var tally=participants.Where(p=>p.isAlive && p.voteTarget>=0).GroupBy(p=>p.voteTarget).OrderByDescending(g=>g.Count()).ToList();
                if(tally.Count>0 && (tally.Count==1 || tally[0].Count()>tally[1].Count()))
                {
                    participants[tally[0].Key].isAlive=false;
                    if(participants.Where((p,i)=>IsWolf(i)).All(p=>!p.isAlive)) End(HuntWinSide.Villagers,"Both werewolves were identified.");
                    else CheckWolfParity();
                }
                if(phase!=HuntMatchPhase.Finished) phase=BoatReady?HuntMatchPhase.Extraction:HuntMatchPhase.Active;
            }
            onStateChanged.Invoke(); return true;
        }
        public void ResumeAfterMeeting(){if(phase==HuntMatchPhase.EmergencyMeeting)phase=BoatReady?HuntMatchPhase.Extraction:HuntMatchPhase.Active;}
        private void CheckWolfParity()
        {
            int wolves=participants.Where((p,i)=>p.isAlive && IsWolf(i)).Count();
            int villagers=participants.Where((p,i)=>p.isAlive && !IsWolf(i)).Count();
            if(wolves==0)End(HuntWinSide.Villagers,"The werewolves have been eliminated.");
            else if(wolves>=villagers)End(HuntWinSide.Wolves,"The werewolves have taken control of Blackthorn.");
        }
        private BoatSystemState Find(BoatSystem system)=>systems.FirstOrDefault(s=>s.system==system);
        private bool Valid(int i)=>i>=0 && i<participants.Count;
        private bool CanAct(int i)=>Valid(i) && participants[i].isAlive && !participants[i].hasEscaped;
        private void End(HuntWinSide side,string reason){if(phase==HuntMatchPhase.Finished)return;winner=side;result=reason;phase=HuntMatchPhase.Finished;onMatchEnded.Invoke();}
        private void EnsureSystems()
        {
            if(systems.Count>0)return;
            foreach(BoatSystem system in Enum.GetValues(typeof(BoatSystem)))
                systems.Add(new BoatSystemState{system=system,requiredMaterials=system==BoatSystem.Hull?3:2,state=BoatPartState.Missing});
        }
    }
}