namespace InterviewsOrganizer.Models.DTOs;

public record ParallelSearchResultDto(
    string Url,
    string Title,
    List<string> Excerpts,
    string? PublishDate = null
);