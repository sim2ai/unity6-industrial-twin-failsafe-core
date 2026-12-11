using System;
using System.Collections.Generic;

namespace PhysicalAILab.DeterministicTwin
{
    public readonly struct LeaseToken : IEquatable<LeaseToken>
    {
        public readonly string ResourceId;
        public readonly string HolderId;
        public readonly long Generation;

        public LeaseToken(string resourceId, string holderId, long generation)
        {
            ResourceId = resourceId ?? string.Empty;
            HolderId = holderId ?? string.Empty;
            Generation = generation;
        }

        public bool Equals(LeaseToken other) =>
            ResourceId == other.ResourceId && HolderId == other.HolderId && Generation == other.Generation;

        public override bool Equals(object obj) => obj is LeaseToken other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(ResourceId, HolderId, Generation);
    }

    public readonly struct GrantRecord : IEquatable<GrantRecord>
    {
        public readonly long SimTick;
        public readonly string ResourceId;
        public readonly string HolderId;
        public readonly long Generation;

        public GrantRecord(long simTick, string resourceId, string holderId, long generation)
        {
            SimTick = simTick;
            ResourceId = resourceId;
            HolderId = holderId;
            Generation = generation;
        }

        public bool Equals(GrantRecord other) =>
            SimTick == other.SimTick &&
            ResourceId == other.ResourceId &&
            HolderId == other.HolderId &&
            Generation == other.Generation;

        public override bool Equals(object obj) => obj is GrantRecord other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(SimTick, ResourceId, HolderId, Generation);
    }

    /// <summary>
    /// Generation-checked exclusive resource arbiter preventing late releases from unlocking a new holder.
    /// Single-resource mutual exclusion does not imply global multi-resource deadlock freedom.
    /// </summary>
    public sealed class SharedResourceArbiter
    {
        private readonly Dictionary<string, LeaseToken> _active = new Dictionary<string, LeaseToken>();
        private readonly Dictionary<string, Queue<string>> _queues = new Dictionary<string, Queue<string>>();
        private readonly Dictionary<string, long> _generations = new Dictionary<string, long>();
        private readonly List<GrantRecord> _grantLog = new List<GrantRecord>();

        public IReadOnlyList<GrantRecord> GrantLog => _grantLog;

        public bool TryGetActiveHolder(string resourceId, out LeaseToken holder) =>
            _active.TryGetValue(resourceId, out holder);

        public bool TryRequestLease(string resourceId, string requesterId, long currentTick, out LeaseToken grantedToken, out int queuePosition)
        {
            if (string.IsNullOrEmpty(resourceId)) throw new ArgumentException("resourceId required", nameof(resourceId));
            if (string.IsNullOrEmpty(requesterId)) throw new ArgumentException("requesterId required", nameof(requesterId));

            if (_active.TryGetValue(resourceId, out var existing))
            {
                if (existing.HolderId == requesterId)
                {
                    grantedToken = existing;
                    queuePosition = 0;
                    return true;
                }

                if (!_queues.TryGetValue(resourceId, out var q))
                {
                    q = new Queue<string>();
                    _queues[resourceId] = q;
                }

                if (!q.Contains(requesterId))
                    q.Enqueue(requesterId);

                grantedToken = default;
                queuePosition = IndexOf(q, requesterId);
                return false;
            }

            long nextGen = _generations.TryGetValue(resourceId, out var g) ? g + 1 : 1;
            _generations[resourceId] = nextGen;
            grantedToken = new LeaseToken(resourceId, requesterId, nextGen);
            _active[resourceId] = grantedToken;
            _grantLog.Add(new GrantRecord(currentTick, resourceId, requesterId, nextGen));
            queuePosition = 0;
            return true;
        }

        public bool TryRelease(LeaseToken token, bool zoneConfirmedClear, long currentTick)
        {
            if (!zoneConfirmedClear) return false;
            if (!_active.TryGetValue(token.ResourceId, out var current)) return false;

            // Reject late release from a stale holder or outdated generation.
            if (current.HolderId != token.HolderId || current.Generation != token.Generation)
                return false;

            _active.Remove(token.ResourceId);
            PromoteNext(token.ResourceId, currentTick);
            return true;
        }

        private void PromoteNext(string resourceId, long currentTick)
        {
            if (!_queues.TryGetValue(resourceId, out var q) || q.Count == 0)
                return;

            string nextRequester = q.Dequeue();
            long nextGen = _generations[resourceId] + 1;
            _generations[resourceId] = nextGen;
            var nextToken = new LeaseToken(resourceId, nextRequester, nextGen);
            _active[resourceId] = nextToken;
            _grantLog.Add(new GrantRecord(currentTick, resourceId, nextRequester, nextGen));
        }

        private static int IndexOf(Queue<string> queue, string item)
        {
            int pos = 1;
            foreach (var q in queue)
            {
                if (q == item) return pos;
                pos++;
            }
            return -1;
        }
    }
}
