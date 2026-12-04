namespace FrostyStore.Models;

/// <summary>Payload dùng chung cho AddAjax / RemoveAjax / UpdateQuantityAjax của giỏ Frosty.</summary>
public class AjaxCartRequest
{
    public int CartItemId { get; set; }
    public int GameId { get; set; }
    public int Quantity { get; set; }
}
