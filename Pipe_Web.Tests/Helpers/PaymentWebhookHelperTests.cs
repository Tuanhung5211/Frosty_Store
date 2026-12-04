using Main.Helpers;

namespace Pipe_Web.Tests.Helpers
{
    public class PaymentWebhookHelperTests
    {
        private const string Secret = "test-secret-at-least-32-characters-long";
        private const string Payload = "The quick brown fox jumps over the lazy dog";

        [Fact]
        public void ComputeSignature_MatchesKnownHmacSha256Vector()
        {
            // HMAC-SHA256("The quick brown fox jumps over the lazy dog", "key")
            var signature = PaymentWebhookHelper.ComputeSignature(Payload, "key");

            Assert.Equal(
                "f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8",
                signature);
        }

        [Fact]
        public void VerifySignature_AcceptsValidSignature_AndRejectsTamperedPayload()
        {
            var signature = PaymentWebhookHelper.ComputeSignature(Payload, Secret);

            Assert.True(PaymentWebhookHelper.VerifySignature(Payload, signature, Secret));
            Assert.True(PaymentWebhookHelper.VerifySignature(Payload, signature.ToUpperInvariant(), Secret));
            Assert.False(PaymentWebhookHelper.VerifySignature(Payload + "!", signature, Secret));
            Assert.False(PaymentWebhookHelper.VerifySignature(Payload, signature, Secret + "x"));
        }

        [Fact]
        public void VerifySignature_RejectsMissingSecretOrSignature()
        {
            var signature = PaymentWebhookHelper.ComputeSignature(Payload, Secret);

            Assert.False(PaymentWebhookHelper.VerifySignature(Payload, null, Secret));
            Assert.False(PaymentWebhookHelper.VerifySignature(Payload, signature, null));
            Assert.False(PaymentWebhookHelper.VerifySignature(Payload, "deadbeef", Secret));
        }
    }
}
