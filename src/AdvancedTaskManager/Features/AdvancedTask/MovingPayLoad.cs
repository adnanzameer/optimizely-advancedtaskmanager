using EPiServer.Core;

namespace AdvancedTaskManager.Features.AdvancedTask
{
    public class MovingPayLoad
    {
        public ContentReference Source { get; set; } = ContentReference.EmptyReference;

        public ContentReference Destination { get; set; } = ContentReference.EmptyReference;
    }
}
