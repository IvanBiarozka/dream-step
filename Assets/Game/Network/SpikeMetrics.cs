using System.Text;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Prediction error of the owning client: own predicted state at tick T vs the server state for T.
    /// </summary>
    public sealed class SpikeMetrics
    {
        public const float Epsilon = 0.01f;

        private double sumError;

        public int Reconciles { get; private set; }
        public int OverEpsilon { get; private set; }
        public int NoHistory { get; private set; }
        public float MaxError { get; private set; }

        public void Record(float error)
        {
            Reconciles++;
            sumError += error;

            if (error > MaxError)
                MaxError = error;

            if (error > Epsilon)
                OverEpsilon++;
        }

        public void RecordMissingHistory() => NoHistory++;

        public void Describe(StringBuilder report)
        {
            double mean = Reconciles > 0 ? sumError / Reconciles : 0d;

            report.AppendLine(
                $"reconciles={Reconciles} overEpsilon({Epsilon}m)={OverEpsilon} noHistory={NoHistory} " +
                $"meanError={mean:F4}m maxError={MaxError:F4}m");
        }
    }
}
