using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace TheHunt.Gameplay
{
    public enum HuntRole { Villager, StalkerWolf, SaboteurWolf, Blacksmith, Scout, Herbalist, Watchman, Investigator }
    public enum HuntMatchPhase { Lobby, Preparation, Active, EmergencyMeeting, Extraction, Finished }
    public enum WagonPart { Wheel, Axle, Harness, LanternOil, RouteKey }
    public enum HuntWinSide { None, Villagers, Wolves }

    [Serializable]
    public sealed class HuntParticipant
    {
        public string displayName;
        public bool isHuman;
        public bool isAlive = true;
        public bool hasEscaped;
        public HuntRole role;
        [NonSerialized] public Transform actor;
        [NonSerialized] public bool hasVoted;
        [NonSerialized] public int voteTarget = -1;
        public HuntParticipant(string name, bool human, Transform transform)
        { displayName = name; isHuman = human; actor = transform; }
    }

    /// <summary>
    /// Authoritative single-scene prototype rules for Blackthorn Extraction.
    /// Multiplayer transport should call these methods on the server/host only.
    /// </summary>
    public sealed class HuntMatchRules : MonoBehaviour
    {
        public const int MinimumPlayers = 8;
        public const int MaximumPlayers = 10;
        public const int WolfCount = 2;
        public const float MatchDurationSeconds = 1080f;

        [Header("Match")]
        [SerializeField] private HuntMatchPhase phase = HuntMatchPhase.Lobby;
        [SerializeField] private float remainingSeconds = MatchDurationSeconds;
        [SerializeField] private List<HuntParticipant> participants = new List<HuntParticipant>();
        [SerializeField] private List<WagonPart> repairedParts = new List<WagonPart>();
        [SerializeField] private int completedMeetings;
        [SerializeField] private HuntWinSide winner;
        [SerializeField] private string resultReason;

        [Header("Events")]
        public UnityEvent onMatchStarted = new UnityEvent();
        public UnityEvent onMeetingCalled = new UnityEvent();
        public UnityEvent onWagonReady = new UnityEvent();
        public UnityEvent onMatchFinished = new UnityEvent();

        public HuntMatchPhase Phase => phase;
        public float RemainingSeconds => remainingSeconds;
        public HuntWinSide Winner => winner;
        public string ResultReason => resultReason;
        public IReadOnlyList<HuntParticipant> Participants => participants;
        public IReadOnlyList<WagonPart> RepairedParts => repairedParts;
        public bool WagonReady => repairedParts.Count == Enum.GetValues(typeof(WagonPart)).Length;

        private void Update()
        {
            if (phase != HuntMatchPhase.Active && phase != HuntMatchPhase.Extraction) return;
            remainingSeconds -= Time.deltaTime;
            if (remainingSeconds <= 0f) Finish(HuntWinSide.Wolves, "The villagers failed to escape before dawn.");
        }

        public bool RegisterParticipant(string displayName, bool isHuman, Transform actor = null)
        {
            if (phase != HuntMatchPhase.Lobby || participants.Count >= MaximumPlayers ||
                string.IsNullOrWhiteSpace(displayName) ||
                participants.Any(p => string.Equals(p.displayName, displayName, StringComparison.OrdinalIgnoreCase)))
                return false;
            participants.Add(new HuntParticipant(displayName, isHuman, actor));
            return true;
        }

        public bool StartMatch()
        {
            if (phase != HuntMatchPhase.Lobby || participants.Count < MinimumPlayers || participants.Count > MaximumPlayers)
                return false;

            // Shuffle deterministically from Unity's runtime RNG; exactly two wolves.
            List<int> order = Enumerable.Range(0, participants.Count).OrderBy(_ => UnityEngine.Random.value).ToList();
            participants.ForEach(p => { p.role = HuntRole.Villager; p.isAlive = true; p.hasEscaped = false; });
            participants[order[0]].role = HuntRole.StalkerWolf;
            participants[order[1]].role = HuntRole.SaboteurWolf;

            var villagerRoles = new[] { HuntRole.Blacksmith, HuntRole.Scout, HuntRole.Herbalist,
                HuntRole.Watchman, HuntRole.Investigator };
            for (int i = 0; i < villagerRoles.Length && i + 2 < order.Count; i++)
                participants[order[i + 2]].role = villagerRoles[i];

            repairedParts.Clear();
            remainingSeconds = MatchDurationSeconds;
            phase = HuntMatchPhase.Active;
            onMatchStarted.Invoke();
            return true;
        }

        public bool RepairPart(int participantIndex, WagonPart part)
        {
            if (phase != HuntMatchPhase.Active || !IsLivingIndex(participantIndex) ||
                repairedParts.Contains(part)) return false;
            repairedParts.Add(part);
            if (WagonReady)
            {
                phase = HuntMatchPhase.Extraction;
                onWagonReady.Invoke();
            }
            return true;
        }

        public bool SabotagePart(int participantIndex, WagonPart part)
        {
            if (phase != HuntMatchPhase.Active || !IsWolf(participantIndex) || !repairedParts.Remove(part))
                return false;
            return true;
        }

        public bool Eliminate(int wolfIndex, int victimIndex)
        {
            if (phase != HuntMatchPhase.Active || !IsWolf(wolfIndex) || !IsLivingIndex(victimIndex) ||
                IsWolf(victimIndex) || wolfIndex == victimIndex) return false;
            participants[victimIndex].isAlive = false;
            CheckWolfWin();
            return true;
        }

        public bool CallMeeting(int callerIndex, int reportedBodyIndex)
        {
            if (phase != HuntMatchPhase.Active || !IsLivingIndex(callerIndex) ||
                reportedBodyIndex < 0 || reportedBodyIndex >= participants.Count ||
                participants[reportedBodyIndex].isAlive) return false;
            phase = HuntMatchPhase.EmergencyMeeting;
            completedMeetings++;
            foreach (var p in participants) { p.hasVoted = false; p.voteTarget = -1; }
            onMeetingCalled.Invoke();
            return true;
        }

        public bool CastVote(int voterIndex, int targetIndex)
        {
            if (phase != HuntMatchPhase.EmergencyMeeting || !IsLivingIndex(voterIndex) ||
                targetIndex < -1 || targetIndex >= participants.Count || targetIndex == voterIndex ||\n                (targetIndex >= 0 && !participants[targetIndex].isAlive))
                return false;
            var voter = participants[voterIndex];
            if (voter.hasVoted) return false;
            voter.hasVoted = true;
            voter.voteTarget = targetIndex; // -1 means abstain
            if (participants.Where(p => p.isAlive).All(p => p.hasVoted)) ResolveMeeting();
            return true;
        }

        public bool Escape(int participantIndex)
        {
            if (phase != HuntMatchPhase.Extraction || !IsLivingIndex(participantIndex)) return false;
            participants[participantIndex].hasEscaped = true;
            if (participants.Where(p => p.isAlive && !IsWolf(participants.IndexOf(p))).All(p => p.hasEscaped))
                Finish(HuntWinSide.Villagers, "The surviving villagers escaped Blackthorn.");
            return true;
        }

        public void ResumeAfterMeeting()
        {
            if (phase == HuntMatchPhase.EmergencyMeeting) phase = WagonReady ? HuntMatchPhase.Extraction : HuntMatchPhase.Active;
        }

        private void ResolveMeeting()
        {
            var totals = participants.Where(p => p.isAlive && p.voteTarget >= 0)
                .GroupBy(p => p.voteTarget).ToDictionary(g => g.Key, g => g.Count());
            if (totals.Count > 0)
            {
                int top = totals.Values.Max();
                var leaders = totals.Where(kv => kv.Value == top).Select(kv => kv.Key).ToList();
                if (leaders.Count == 1)
                {
                    int target = leaders[0];
                    participants[target].isAlive = false;
                    CheckVillagerWinByVotes();
                }
            }
            if (phase != HuntMatchPhase.Finished) ResumeAfterMeeting();
        }

        private void CheckWolfWin()
        {
            int livingWolves = participants.Count(p => p.isAlive && IsWolf(participants.IndexOf(p)));
            int livingVillagers = participants.Count(p => p.isAlive && !IsWolf(participants.IndexOf(p)));
            if (livingWolves >= livingVillagers) Finish(HuntWinSide.Wolves, "The wolves have taken control of the village.");
        }

        private void CheckVillagerWinByVotes()
        {
            if (participants.Where((p, i) => IsWolf(i)).All(p => !p.isAlive))
                Finish(HuntWinSide.Villagers, "Both werewolves were identified and eliminated.");
        }

        private bool IsLivingIndex(int i) => i >= 0 && i < participants.Count && participants[i].isAlive;
        private bool IsWolf(int i) => i >= 0 && i < participants.Count &&
            (participants[i].role == HuntRole.StalkerWolf || participants[i].role == HuntRole.SaboteurWolf);

        private void Finish(HuntWinSide side, string reason)
        {
            if (phase == HuntMatchPhase.Finished) return;
            winner = side;
            resultReason = reason;
            phase = HuntMatchPhase.Finished;
            onMatchFinished.Invoke();
        }
    }
}
