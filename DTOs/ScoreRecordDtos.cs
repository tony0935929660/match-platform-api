namespace MatchPlatformApi.DTOs;

public class ScoreRecordCreateRequest
{
    public int MatchId { get; set; }
    public int TeamHomeScore { get; set; }
    public List<int> TeamHomePlayers { get; set; } = new List<int>();
    public int TeamGuestScore { get; set; }
    public List<int> TeamGuestPlayers { get; set; } = new List<int>();
}

public class ScoreRecordResponse
{
    public int Id { get; set; }
    public int MatchId { get; set; }
    public int TeamHomeScore { get; set; }
    public List<int> TeamHomePlayers { get; set; } = new List<int>();
    public int TeamGuestScore { get; set; }
    public List<int> TeamGuestPlayers { get; set; } = new List<int>();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<string> TeamHomePlayerNames { get; set; } = new List<string>();
    public List<string> TeamGuestPlayerNames { get; set; } = new List<string>();
}
