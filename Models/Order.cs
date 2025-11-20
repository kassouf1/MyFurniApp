using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FurniApp.Models
{
    public class Order
    {
        [Key]
        public int Id { get; set; }
        public int? UserId { get; set; }

        [ForeignKey("UserId")]
        public UserAccount? User { get; set; }

        [Required]
        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Required, StringLength(1000)]
        public string FirstName { get; set; }

        [Required, StringLength(1000)]
        public string LastName { get; set; }

        [Required, StringLength(2000)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? CompanyName { get; set; }

        [Required, StringLength(2000)]
        public string Address { get; set; }

        [StringLength(1000)]
        public string? State { get; set; }

        [StringLength(1000)]
        public string Country { get; set; }

        [StringLength(500)]
        public string? PostalCode { get; set; }

        [StringLength(2000)]
        public string Email { get; set; }

        [StringLength(1000)]
        public string Phone { get; set; }

        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal Total { get; set; }

        [StringLength(500)]
        public string? CouponCode { get; set; }

        [StringLength(500)]
        public string PaymentMethod { get; set; } = "Bank Transfer";

        [StringLength(4000)]
        public string? Notes { get; set; }

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    }

    public class OrderItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        [ForeignKey("OrderId")]
        public Order Order { get; set; }

        [Required]
        public int ProductId { get; set; }

        [StringLength(500)]
        public string Title { get; set; }

        public decimal Price { get; set; }

        public int Quantity { get; set; }
    }
}
