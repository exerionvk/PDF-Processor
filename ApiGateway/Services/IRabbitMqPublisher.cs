using ApiGateway.Models;

namespace ApiGateway.Services
{
    public interface IRabbitMqPublisher
    {
        void Publish(ProcessingMessage message);
    }
}