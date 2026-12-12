using System;

namespace Aoc.Simulation
{
    [Flags]
    public enum DiplomaticPolicy : byte { None = 0, Vision = 1, Support = 2, Control = 4 }

    public sealed partial class Match
    {
        private DiplomaticPolicy[,] diplomaticGrants;
        private DiplomaticRelation[,] diplomaticOffers;

        /// <summary>Initial scenario options become independent directional grants. Relations still gate their effect.</summary>
        private void InitializeDiplomaticPolicies()
        {
            diplomaticGrants = new DiplomaticPolicy[PlayerCount,PlayerCount];
            diplomaticOffers = new DiplomaticRelation[PlayerCount,PlayerCount];
            var defaults = (SharedVision ? DiplomaticPolicy.Vision : DiplomaticPolicy.None) |
                (SharedSupport ? DiplomaticPolicy.Support : DiplomaticPolicy.None) |
                (SharedControl ? DiplomaticPolicy.Control : DiplomaticPolicy.None);
            for (int owner = 0; owner < PlayerCount; owner++) for (int recipient = 0; recipient < PlayerCount; recipient++)
            {
                diplomaticOffers[owner,recipient] = Relation(owner,recipient);
                if (owner != recipient) diplomaticGrants[owner,recipient] = TeamOf(owner) == TeamOf(recipient) ? defaults : defaults & DiplomaticPolicy.Vision;
            }
        }

        /// <summary>Inspect what an owner has offered, separately from what the recipient offers in return.</summary>
        public DiplomaticPolicy Policy(int owner,int recipient) => ValidPlayer(owner) && ValidPlayer(recipient) && diplomaticGrants != null ? diplomaticGrants[owner,recipient] : DiplomaticPolicy.None;

        /// <summary>Grants are unilateral but usable only while both participants are active and allied.</summary>
        public bool HasDiplomaticGrant(int owner,int recipient,DiplomaticPolicy permission) =>
            owner != recipient && ValidPlayer(owner) && ValidPlayer(recipient) && !IsEliminated(owner) && !IsEliminated(recipient) &&
            Relation(owner,recipient) == DiplomaticRelation.Ally && (Policy(owner,recipient) & permission) == permission;

        /// <summary>Only the granting player changes their own policy; the other player's policy is untouched.</summary>
        public bool QueueDiplomaticPolicy(int owner,int recipient,DiplomaticPolicy policy)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || !ValidPlayer(owner) || !ValidPlayer(recipient) ||
                owner == recipient || IsEliminated(owner) || IsEliminated(recipient) || ((int)policy & ~7) != 0) return false;
            orders.Add(new Order { Kind = OrderKind.DiplomaticPolicy, Faction = owner, TargetId = recipient, ExpectedItem = (int)policy }); return true;
        }

        /// <summary>Read the unilateral desired relation, not the current bilateral agreement.</summary>
        public DiplomaticRelation DiplomaticOffer(int owner, int recipient) =>
            ValidPlayer(owner) && ValidPlayer(recipient) ? diplomaticOffers[owner,recipient] : DiplomaticRelation.Enemy;

        /// <summary>Queue a player proposal. More friendly relations require both parties; downgrades take effect immediately.</summary>
        public bool QueueDiplomaticOffer(int owner, int recipient, DiplomaticRelation desired)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || !ValidPlayer(owner) || !ValidPlayer(recipient) ||
                owner == recipient || IsEliminated(owner) || IsEliminated(recipient) || (uint)desired > (uint)DiplomaticRelation.Ally) return false;
            orders.Add(new Order { Kind = OrderKind.DiplomaticOffer, Faction = owner, TargetId = recipient, SettlementId = (int)desired });
            return true;
        }

        /// <summary>Resolve the less friendly of both offers and use the existing ceasefire cleanup pipeline.</summary>
        private void ApplyDiplomaticOffer(Order order)
        {
            int owner = order.Faction, recipient = order.TargetId;
            if (!ValidPlayer(owner) || !ValidPlayer(recipient) || IsEliminated(owner) || IsEliminated(recipient)) return;
            diplomaticOffers[owner,recipient] = (DiplomaticRelation)order.SettlementId;
            var agreed = (DiplomaticRelation)Math.Min((int)diplomaticOffers[owner,recipient], (int)diplomaticOffers[recipient,owner]);
            if (agreed != Relation(owner,recipient)) ApplyDiplomaticRelation(owner,recipient,agreed);
        }

        private void ApplyDiplomaticPolicy(Order order)
        {
            if (!ValidPlayer(order.Faction) || !ValidPlayer(order.TargetId) || IsEliminated(order.Faction) || IsEliminated(order.TargetId)) return;
            diplomaticGrants[order.Faction,order.TargetId] = (DiplomaticPolicy)order.ExpectedItem;
        }
    }
}
