namespace QuizPlatform.Models
{
    public class Attempt
    {
        public int Id { get; set; }
        public int TestId { get; set; }
        public int StudentId { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public int Score { get; set; }
        public int MaxScore { get; set; }
    }
}