using DoAnLTW.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace DoAnLTW.Controllers
{
    public class HomeController : Controller
    {
        QL_BANGIAYEntities1 db = new QL_BANGIAYEntities1();
        const string MA_NV_ONLINE = "NV00001";
        public ActionResult Index()
        {
            var dssp = db.SANPHAMs.ToList();
            return View(dssp);
        }

        public ActionResult DMLoaiSanPham()
        {
            var dsLoai = db.SANPHAMs.Select(s => s.LOAISP).Distinct().ToList();
            return PartialView(dsLoai);
        }

        public ActionResult PhanLoaiSPTheoDM(string loaiSP)
        {
            var dssp = db.SANPHAMs.Where(t => t.LOAISP == loaiSP).ToList();
            return View("Index", dssp);
        }

        public ActionResult DangKy()
        {
            return View();
        }

        [HttpPost]
        public ActionResult DangKy(KHACHHANG kh)
        {
            ModelState.Remove("MAKH");

            if (!ModelState.IsValid) return View(kh);

            if (db.KHACHHANGs.Any(x => x.SDT == kh.SDT))
            {
                ModelState.AddModelError("SDT", "Số điện thoại này đã được đăng ký!");
                return View(kh);
            }

            try
            {
                kh.MAKH = GenerateId("KH");
                if (kh.NGAYSINH == null) kh.NGAYSINH = DateTime.Now.AddYears(-18);
                db.KHACHHANGs.Add(kh);
                db.SaveChanges();

                TempData["Success"] = "Đăng ký thành công!";
                return RedirectToAction("DangNhap");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi: " + ex.Message;
                return View(kh);
            }
        }
        public ActionResult DangNhap()
        {
            return View();
        }

        [HttpPost]
        public ActionResult DangNhap(string sdt)
        {
            var kh = db.KHACHHANGs.FirstOrDefault(k => k.SDT == sdt);

            if (kh != null)
            {
                Session["kh"] = kh;
                Session["TenHienThi"] = kh.HOTEN;
                return RedirectToAction("Index", "Home");
            }

            ViewBag.ThongBao = "Số điện thoại chưa được đăng ký!";
            return View();
        }

        public ActionResult DangXuat()
        {
            Session["kh"] = null;
            Session["GioHang"] = null;
            return RedirectToAction("DangNhap", "Home");
        }

        // ================= TÌM KIẾM & CHI TIẾT =================

        [HttpGet]
        public ActionResult TimKiem(string tuKhoa)
        {
            var dssp = db.SANPHAMs.Where(t => t.TENSP.Contains(tuKhoa)).ToList();
            return View("Index", dssp);
        }

        public ActionResult ChiTietSanPham(string maSP)
        {
            if (string.IsNullOrEmpty(maSP)) return HttpNotFound();
            var sanPham = db.SANPHAMs
                .Include(s => s.NHACUNGCAP)
                .FirstOrDefault(s => s.MASP == maSP);

            if (sanPham == null) return HttpNotFound();
            return View(sanPham);
        }

        // ================= GIỎ HÀNG (CART) =================
        private CartItem TaoCartItemTuSanPham(SANPHAM sp, List<KHUYENMAI> danhSachKhuyenMai)
        {
            var khuyenMai = danhSachKhuyenMai.FirstOrDefault(k => k.MASP == sp.MASP);
            decimal giaKhuyenMai = (decimal)sp.DONGIA;
            string tenKhuyenMai = null;

            if (khuyenMai != null && khuyenMai.GIAMGIA > 0)
            {
                giaKhuyenMai = (decimal)sp.DONGIA * (1 - (decimal)khuyenMai.GIAMGIA / 100);
                tenKhuyenMai = khuyenMai.TENKM;
            }

            return new CartItem
            {
                MaSP = sp.MASP,
                TenSP = sp.TENSP,
                HinhAnh = sp.HINHANH,
                DonGia = (decimal)sp.DONGIA,
                GiaKhuyenMai = giaKhuyenMai,
                SoLuong = 1,
                KhuyenMaiApDung = tenKhuyenMai
            };
        }

        private CartItem ApDungKhuyenMai(CartItem item, List<KHUYENMAI> khuyenMais)
        {
            var khuyenMai = khuyenMais.FirstOrDefault(k => k.MASP == item.MaSP);
            if (khuyenMai != null && khuyenMai.GIAMGIA > 0)
            {
                item.GiaKhuyenMai = item.DonGia * (1 - (decimal)khuyenMai.GIAMGIA / 100);
                item.KhuyenMaiApDung = khuyenMai.TENKM;
            }
            else
            {
                item.GiaKhuyenMai = item.DonGia;
                item.KhuyenMaiApDung = null;
            }
            return item;
        }
        public List<CartItem> LayGioHang()
        {
            List<CartItem> lstGioHang = Session["GioHang"] as List<CartItem>;
            if (lstGioHang == null)
            {
                lstGioHang = new List<CartItem>();
                Session["GioHang"] = lstGioHang;
            }
            return lstGioHang;
        }

        public ActionResult ThemGioHang(string maSP, string url)
        {


            var sp = db.SANPHAMs.FirstOrDefault(s => s.MASP == maSP);
            if (sp == null) return RedirectToAction("Index");

            int tonKho = sp.QUANLYKHO?.SOLUONGHANG ?? 0;
            if (tonKho <= 0)
                return Content("<script>alert('Sản phẩm này hiện đã hết hàng!'); window.history.back();</script>");
            var khuyenMais = db.KHUYENMAIs.Where(k => k.TRANGTHAI == "Còn" && k.NGAYKT >= DateTime.Now).ToList();
            var cartItem = TaoCartItemTuSanPham(sp, khuyenMais);
            var gioHang = Session["GioHang"] as List<CartItem> ?? new List<CartItem>();
            var existing = gioHang.FirstOrDefault(i => i.MaSP == maSP);

            if (existing != null)
            {
                existing.SoLuong++;
                ApDungKhuyenMai(existing, khuyenMais);
            }
            else
            {
                gioHang.Add(cartItem);
            }

            Session["GioHang"] = gioHang;
            return RedirectToAction("Index");
        }

        public ActionResult XemGioHang()
        {
            var gioHang = LayGioHang();
            if (gioHang == null || !gioHang.Any())
            {
                ViewBag.ThongBao = "Giỏ hàng trống";
                ViewBag.TongTien = 0;
                return View(new List<CartItem>());
            }

            var khuyenMais = db.KHUYENMAIs.Where(k => k.TRANGTHAI == "Còn" && k.NGAYKT >= DateTime.Now).ToList();
            foreach (var item in gioHang)
            {
                ApDungKhuyenMai(item, khuyenMais);
            }

            ViewBag.TongTien = gioHang.Sum(item => item.ThanhTien);
            return View(gioHang);
        }

        [HttpPost]
        public ActionResult CapNhatGioHang(string maSP, int soLuongMoi)
        {
            var gioHang = LayGioHang();
            var cartItem = gioHang.FirstOrDefault(n => n.MaSP == maSP);

            if (cartItem != null && soLuongMoi > 0)
            {
                cartItem.SoLuong = soLuongMoi;
                var khuyenMais = db.KHUYENMAIs.Where(k => k.TRANGTHAI == "Còn" && k.NGAYKT >= DateTime.Now).ToList();
                ApDungKhuyenMai(cartItem, khuyenMais);
            }

            Session["GioHang"] = gioHang;
            return RedirectToAction("XemGioHang");
        }

        public ActionResult XoaGioHang(string maSP)
        {
            var gioHang = LayGioHang();
            gioHang.RemoveAll(n => n.MaSP == maSP);
            Session["GioHang"] = gioHang;
            return RedirectToAction("XemGioHang");
        }

        // ================= ĐẶT HÀNG (CHECKOUT) =================

        [HttpGet]
        public ActionResult DatHang()
        {
            if (Session["kh"] == null) return RedirectToAction("DangNhap", "Home");
            List<CartItem> lstGioHang = LayGioHang();
            if (lstGioHang == null || lstGioHang.Count == 0) return RedirectToAction("Index", "Home");
            KHACHHANG khSession = Session["kh"] as KHACHHANG;
            KHACHHANG khDB = db.KHACHHANGs.FirstOrDefault(k => k.MAKH == khSession.MAKH);

            ViewBag.TongTien = lstGioHang.Sum(n => n.ThanhTien);
            ViewBag.TongSoLuong = lstGioHang.Sum(n => n.SoLuong);
            ViewBag.ThongTinKhachHang = khDB;

            return View(lstGioHang);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatHang(string sdtNhan, string diaChiNhan)
        {
            if (Session["kh"] == null) return RedirectToAction("DangNhap", "Home");

            var lstGioHang = LayGioHang();
            if (lstGioHang == null || !lstGioHang.Any())
                return RedirectToAction("Index", "Home");

            var khSession = Session["kh"] as KHACHHANG;

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var khDB = db.KHACHHANGs.FirstOrDefault(k => k.MAKH == khSession.MAKH);
                    if (khDB != null)
                    {
                        khDB.SDT = sdtNhan;
                        khDB.DIACHI = diaChiNhan;
                        db.SaveChanges();
                    }
                    decimal tongTien = lstGioHang.Sum(item => item.ThanhTien);
                    var hd = new HOADON
                    {
                        MAHD = GenerateId("HD"),
                        MAKH = khSession.MAKH,
                        MANV = "NV00001",
                        NGAYLAP = DateTime.Now,
                        TONGTIEN = tongTien,
                        TRANGTHAI = "Chờ xử lý"
                    };

                    db.HOADONs.Add(hd);
                    db.SaveChanges();
                    foreach (var item in lstGioHang)
                    {
                        var ct = new CHITIETHOADON
                        {
                            MAHD = hd.MAHD,
                            MASP = item.MaSP,
                            SOLUONG = item.SoLuong,
                            GIASANPHAM = item.GiaKhuyenMai,
                            THANHTIEN = item.ThanhTien
                        };

                        db.CHITIETHOADONs.Add(ct);
                        var sanPham = db.SANPHAMs.Include(s => s.QUANLYKHO)
                                                  .FirstOrDefault(s => s.MASP == item.MaSP);
                        if (sanPham?.QUANLYKHO != null)
                        {
                            sanPham.QUANLYKHO.SOLUONGHANG -= item.SoLuong;
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    // Xóa giỏ hàng
                    Session["GioHang"] = null;
                    TempData["Success"] = "Đặt hàng thành công! Mã đơn: " + hd.MAHD;

                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["Error"] = "Đặt hàng thất bại. Vui lòng thử lại.";
                    return View(lstGioHang);
                }
            }
        }

        public ActionResult XacNhanDonHang()
        {
            return View();
        }

        private string GenerateId(string prefix)
        {
            string lastId = "";

            if (prefix == "HD")
            {
                lastId = db.HOADONs.OrderByDescending(x => x.MAHD).Select(x => x.MAHD).FirstOrDefault();
            }
            else if (prefix == "KH")
            {
                lastId = db.KHACHHANGs.OrderByDescending(x => x.MAKH).Select(x => x.MAKH).FirstOrDefault();
            }

            if (string.IsNullOrEmpty(lastId))
            {
                return prefix + "00001";
            }
            string numberPart = lastId.Substring(prefix.Length);
            int number = int.Parse(numberPart);
            number++;
            return prefix + number.ToString("D5");
        }

        public ActionResult ThongTinTaiKhoan()
        {
            if (Session["kh"] == null) return RedirectToAction("DangNhap");

            KHACHHANG khSession = Session["kh"] as KHACHHANG;
            var kh = db.KHACHHANGs.Include(k => k.THETHANHVIENs)
                                  .FirstOrDefault(k => k.MAKH == khSession.MAKH);

            return View(kh);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatThongTin(KHACHHANG model)
        {
            if (ModelState.IsValid)
            {
                var khSession = Session["kh"] as KHACHHANG;

                if (khSession == null)
                {
                    return RedirectToAction("DangNhap", "Home");
                }
                if (khSession.MAKH != model.MAKH)
                {
                    return RedirectToAction("DangNhap", "Home");
                }
                var khInDB = db.KHACHHANGs.FirstOrDefault(k => k.MAKH == model.MAKH);

                if (khInDB == null)
                {
                    return RedirectToAction("DangNhap", "Home");
                }
                khInDB.HOTEN = model.HOTEN;
                khInDB.SDT = model.SDT;
                khInDB.DIACHI = model.DIACHI;
                khInDB.NGAYSINH = model.NGAYSINH;

                try
                {
                    db.SaveChanges();
                    TempData["SuccessMessage"] = "Cập nhật thông tin thành công!";
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Không thể lưu thông tin. Vui lòng thử lại.");
                }
            }
            return RedirectToAction("ThongTinTaiKhoan");
        }
        public ActionResult LichSuDonHang()
        {
            if (Session["kh"] == null) return RedirectToAction("DangNhap");
            KHACHHANG kh = Session["kh"] as KHACHHANG;
            var lsDonHang = db.HOADONs.Where(h => h.MAKH == kh.MAKH)
                                      .OrderByDescending(h => h.NGAYLAP)
                                      .ToList();
            return View(lsDonHang);
        }
    }
}