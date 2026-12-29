namespace StoreSuiteSM.Application.DTOs;

public class CustomerFeedbackPhotoDto
{
    public int Id { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsFeatured { get; set; }
    public string? CustomerName { get; set; }
    public int? Rating { get; set; }
}
