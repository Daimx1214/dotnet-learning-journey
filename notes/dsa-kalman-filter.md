# Kalman Filter

The Kalman filter estimates the hidden state of a moving system — a vehicle's
position, a sensor's true temperature — from noisy measurements. It maintains
two things: a state estimate and a covariance expressing how uncertain that
estimate is. Each cycle it predicts the state forward using a motion model,
then corrects the prediction with the new measurement, weighting the two by
their relative uncertainties. For linear systems with Gaussian noise it is
provably the optimal estimator, which is why it sits inside GPS receivers,
drones, and spacecraft navigation.

## How It Works

The predict step applies the state transition: x̂ = F·x̂ and
P = F·P·Fᵀ + Q, where F describes the dynamics (for constant velocity, position
gains velocity × Δt) and Q is the process-noise covariance, which grows the
uncertainty. The update step computes the Kalman gain
K = P·Hᵀ / (H·P·Hᵀ + R), where H maps state to measurement and R is the
measurement-noise covariance. The estimate is then corrected by
x̂ ← x̂ + K·(z - H·x̂), where z is the measurement and (z - H·x̂) is the
innovation, and the covariance shrinks to P ← (I - K·H)·P. When measurements
are precise (small R), K is near 1 and the filter trusts them; when the
prediction is confident (small P), K is near 0 and it mostly ignores them.
For non-linear dynamics the Extended and Unscented Kalman filters linearize
or sample around the current estimate.

## Worked Example

Track a 1D quantity directly measured, so H = 1. Suppose the prediction is
x̂ = 10 with uncertainty P = 4, and a measurement z = 12 arrives with noise
variance R = 1. The Kalman gain is K = P / (P + R) = 4/5 = 0.8, so the
updated estimate is 10 + 0.8·(12 - 10) = 11.6, much closer to the measurement
because the measurement is the more trustworthy source. The new uncertainty
is P = (1 - 0.8)·4 = 0.8. Next cycle, prediction adds process noise Q = 0.2,
so P becomes 1.0 while x̂ stays 11.6 (no motion model here). A measurement
z = 13 with R = 1 gives K = 1/(1+1) = 0.5, updating the estimate to
11.6 + 0.5·1.4 = 12.3 and P to 0.5. Each measurement pulls the estimate in
and tightens the uncertainty, while process noise keeps it from collapsing
to zero and ignoring future data.

```csharp
// 1D Kalman filter for a directly measured quantity.
class Kalman1D
{
    public double X { get; private set; }  // estimate
    public double P { get; private set; }  // uncertainty (variance)

    public Kalman1D(double x0, double p0) { X = x0; P = p0; }

    public void Predict(double q) => P += q;  // process noise grows P

    public double Update(double z, double r)
    {
        double k = P / (P + r);   // Kalman gain
        X += k * (z - X);
        P = (1 - k) * P;
        return X;
    }
}
```

## Complexity and Pitfalls

Each step is O(d³) in the state dimension d for the matrix products, trivial
for the small states in tracking. Pitfalls: the filter is only as good as its
noise model — underestimate R and it chases measurement noise, underestimate
Q and it becomes overconfident and lags real changes; the Gaussian assumption
breaks with outliers, which can yank the estimate (gate or reject wild
innovations); and applying the plain filter to strongly non-linear motion
gives biased results, which is what the EKF/UKF variants address.

## Key Takeaways

- The filter alternates predict (dynamics plus process noise) and update
  (measurement correction weighted by the Kalman gain).
- K = P/(P+R) in 1D: trust whichever of prediction or measurement is less
  uncertain.
- In the example, K = 0.8 moves the estimate from 10 to 11.6 and cuts P
  from 4 to 0.8.
- Tuning Q and R honestly is most of the practical work.
