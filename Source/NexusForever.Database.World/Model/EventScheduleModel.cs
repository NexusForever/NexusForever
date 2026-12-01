namespace NexusForever.Database.World.Model
{
    public class EventScheduleModel
    {
        public uint Id { get; set; }
        public string StartExpression { get; set; }
        public uint Length { get; set; }
        public string Description { get; set; }
    }
}
