using System;
using System.Collections.Generic;

namespace GolfStrategyLab.Simulation.Core
{
    public sealed class BounceResult
    {
        // Adjacent After / Before states bound each simulated airborne segment.
        public IReadOnlyList<ImpactResult> Impacts { get; }
        public BallState GroundEntry { get; }
        public double ElapsedTime { get; }
        public double OmittedVerticalEnergy { get; }

        internal BounceResult(List<ImpactResult> impacts, BallState entry, double initialTime, double omittedEnergy)
        {
            Impacts = impacts.AsReadOnly();
            GroundEntry = entry;
            ElapsedTime = entry.Time - initialTime;
            OmittedVerticalEnergy = omittedEnergy;
        }
    }

    public static class BounceModel
    {
        public static BounceResult ToGroundEntry(BallState firstContact, double groundHeight, BounceParameters parameters,
                                                 AerodynamicFlight flight, double stepSize) =>
            ToGroundEntry(firstContact, groundHeight, parameters, flight, stepSize, null);

        internal static BounceResult ToGroundEntry(BallState firstContact, double groundHeight, BounceParameters parameters,
                                                  AerodynamicFlight flight, double stepSize, Func<BallState, BallState> nextContact,
                                                  Func<BallState, ImpactResult> resolve = null)
        {
            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));
            if (flight == null)
                throw new ArgumentNullException(nameof(flight));
            RungeKutta4.ValidateStepSize(stepSize);
            ImpactModel.ValidateContact(firstContact, groundHeight);
            var impacts = new List<ImpactResult>();
            if (firstContact.Velocity.Y == 0)
                return new BounceResult(impacts, firstContact, firstContact.Time, 0);

            var incoming = firstContact;
            while (true)
            {
                var impact = resolve == null ? ImpactModel.Resolve(incoming, groundHeight, parameters) : resolve(incoming);
                impacts.Add(impact);
                var outgoing = impact.After;
                var velocity = outgoing.Velocity;
                if (velocity.Y <= parameters.ExitVerticalSpeed)
                {
                    var entry = new BallState(outgoing.Time, outgoing.Position,
                                              new Vector3d(velocity.X, 0, velocity.Z), outgoing.AngularVelocity);
                    double omittedEnergy = 0.5 * GolfEquipmentSpecs.BallMass * velocity.Y * velocity.Y;
                    if (!double.IsFinite(omittedEnergy))
                        throw new ArithmeticException("Omitted vertical energy exceeds the supported range.");
                    return new BounceResult(impacts, entry, firstContact.Time, omittedEnergy);
                }

                if (impacts.Count >= parameters.MaxImpacts)
                    throw new InvalidOperationException("Impact limit reached before ground entry.");

                incoming = nextContact == null ? flight.FirstGroundContact(outgoing, groundHeight, stepSize).State
                                               : nextContact(outgoing);
                if (incoming.Time <= outgoing.Time || incoming.Velocity.Y >= 0)
                    throw new ArithmeticException("Rebound did not reach a later descending contact.");
            }
        }
    }
}
