using System.Threading.Channels;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.BackgroundServices
{
    public class TokenRevocationChannel
    {
        private readonly Channel<TokenRevocationMessage> _channel;

        public TokenRevocationChannel()
        {
            // Bounded channel to prevent infinite memory growth if consumer is slow
            var options = new BoundedChannelOptions(1000)
            {
                FullMode = BoundedChannelFullMode.Wait
            };
            _channel = Channel.CreateBounded<TokenRevocationMessage>(options);
        }

        public async Task AddRevocationEventAsync(TokenRevocationMessage message)
        {
            await _channel.Writer.WriteAsync(message);
        }

        public IAsyncEnumerable<TokenRevocationMessage> ReadAllAsync(System.Threading.CancellationToken cancellationToken)
        {
            return _channel.Reader.ReadAllAsync(cancellationToken);
        }
    }
}
