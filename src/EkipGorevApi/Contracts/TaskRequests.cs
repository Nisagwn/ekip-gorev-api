using System.ComponentModel.DataAnnotations;
using EkipGorevApi.Domain;

namespace EkipGorevApi.Contracts;

/// <summary>
/// Görev oluşturma ve güncelleme aynı alanları alır. Durum burada yoktur; yalnızca kendi adresinden değişir.
/// </summary>
public class SaveTaskRequest
{
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [MaxLength(200, ErrorMessage = "Başlık en fazla 200 karakter olabilir.")]
    public string Title { get; init; } = "";

    [Required(ErrorMessage = "Atanan kişi zorunludur.")]
    public int? AssigneeId { get; init; }

    [Required(ErrorMessage = "Öncelik zorunludur.")]
    public TaskPriority? Priority { get; init; }

    [Required(ErrorMessage = "Son tarih zorunludur.")]
    public DateOnly? DueDate { get; init; }
}

public class ChangeStatusRequest
{
    [Required(ErrorMessage = "Yeni durum zorunludur.")]
    public TaskItemStatus? Status { get; init; }
}

public class AddSubTaskRequest
{
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [MaxLength(200, ErrorMessage = "Başlık en fazla 200 karakter olabilir.")]
    public string Title { get; init; } = "";
}

public class TaskListQuery
{
    public TaskItemStatus? Status { get; init; }

    public int? AssigneeId { get; init; }

    [Range(1, 1_000_000, ErrorMessage = "Sayfa 1 ile 1.000.000 arasında olmalıdır.")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "Sayfa boyutu 1 ile 100 arasında olmalıdır.")]
    public int PageSize { get; init; } = 20;
}
