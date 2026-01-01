using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Data.SqlClient;
using DoAnLTW.Models;
namespace DoAnLTW.Models
{
    
    public class CartItem
    {

        public string MaSP { get; set; }
        public string TenSP { get; set; }
        public string HinhAnh { get; set; }
        public decimal DonGia { get; set; }
        public decimal GiaKhuyenMai { get; set; }
        public int SoLuong { get; set; }
        public decimal ThanhTien
        {
            get { return GiaKhuyenMai * SoLuong; }
        }

        public string KhuyenMaiApDung { get; set; }
    }
}