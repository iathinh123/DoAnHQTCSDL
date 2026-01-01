using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using DoAnLTW.Models;

namespace DoAnLTW.Controllers
{
    public class AdminController : Controller
    {
        private QL_BANGIAYEntities1 db = new QL_BANGIAYEntities1();

        // ================= 1. QUẢN LÝ SẢN PHẨM =================

        [PhanQuyen]
        public ActionResult Index()
        {
            var sanPhams = db.SANPHAMs.Include(s => s.NHACUNGCAP).Include(s => s.QUANLYKHO);
            return View(sanPhams.ToList());
        }

        [PhanQuyen(QuyenChoPhep = "Quản lý,Thủ kho")]
        public ActionResult Create()
        {
            ViewBag.ListNCC = new SelectList(db.NHACUNGCAPs, "MANCC", "TENNCC");
            ViewBag.ListKho = new SelectList(db.QUANLYKHOes, "MAKHO", "DIADIEM");
            ViewBag.GoiYLoaiSP = db.SANPHAMs.Select(s => s.LOAISP).Distinct().ToList();
            return View();
        }

        [HttpPost]
        [PhanQuyen(QuyenChoPhep = "Quản lý,Thủ kho")]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "TENSP,LOAISP,DONGIA,MAKHO,MANCC")] SANPHAM sanPham, HttpPostedFileBase HinhAnhUpload,
            QUANLYKHO themKho)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    const int CHAR_LENGTH = 10;
                    if (!string.IsNullOrEmpty(sanPham.MANCC))
                    {
                        sanPham.MANCC = sanPham.MANCC.PadRight(CHAR_LENGTH).Substring(0, CHAR_LENGTH);
                    }
                    else
                    {
                        ModelState.AddModelError("MANCC", "Vui lòng chọn nhà cung cấp.");
                        return View("Add", sanPham);
                    }
                    if (!string.IsNullOrEmpty(sanPham.MAKHO))
                    {
                        sanPham.MAKHO = sanPham.MAKHO.PadRight(CHAR_LENGTH).Substring(0, CHAR_LENGTH);
                    }
                    else
                    {
                        ModelState.AddModelError("MAKHO", "Vui lòng chọn kho.");
                        return View("Add", sanPham);
                    }
                    sanPham.MASP = GenerateId("SP");
                    if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                    {
                        string fileName = Path.GetFileName(HinhAnhUpload.FileName);
                        string path = Server.MapPath("~/Content/HinhAnhGiay/" + fileName);
                        string directory = Path.GetDirectoryName(path);
                        if (!Directory.Exists(directory))
                        {
                            Directory.CreateDirectory(directory);
                        }

                        HinhAnhUpload.SaveAs(path);
                        sanPham.HINHANH = fileName;
                    }
                    else
                    {
                        sanPham.HINHANH = "default.jpg";
                    }
                    if(db.QUANLYKHOes.All(kho => kho.MAKHO != themKho.MAKHO))
                    {
                        db.QUANLYKHOes.Add(themKho);
                    }
                    db.SANPHAMs.Add(sanPham);
                    db.SaveChanges();

                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("LỖI CHI TIẾT: " + ex.ToString());
                ModelState.AddModelError("", "Lỗi hệ thống: " + (ex.InnerException?.Message ?? ex.Message));
            }
            ViewBag.ListNCC = new SelectList(db.NHACUNGCAPs, "MANCC", "TENNCC");
            ViewBag.ListKho = new SelectList(db.QUANLYKHOes, "MAKHO", "DIADIEM");
            ViewBag.GoiYLoaiSP = db.SANPHAMs.Select(s => s.LOAISP).Distinct().ToList();

            return View(sanPham);
        }

        [PhanQuyen(QuyenChoPhep = "Quản lý,Thủ kho")]
        public ActionResult Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            SANPHAM sanPham = db.SANPHAMs.Find(id);
            if (sanPham == null) return HttpNotFound();

            ViewBag.MANCC = new SelectList(db.NHACUNGCAPs, "MANCC", "TENNCC", sanPham.MANCC);
            ViewBag.MAKHO = new SelectList(db.QUANLYKHOes, "MAKHO", "DIADIEM", sanPham.MAKHO);
            return View("Sua", sanPham);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [PhanQuyen(QuyenChoPhep = "Quản lý,Thủ kho")]
        public ActionResult Edit([Bind(Include = "MASP,TENSP,LOAISP,DONGIA,MAKHO,MANCC")] SANPHAM sanPham, HttpPostedFileBase HinhAnhUpload)
        {
            if (ModelState.IsValid)
            {
                if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                {
                    string fileName = Path.GetFileName(HinhAnhUpload.FileName);
                    string path = Server.MapPath("~/Content/HinhAnhGiay/" + fileName);
                    string directory = Path.GetDirectoryName(path);
                    if (!Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    HinhAnhUpload.SaveAs(path);
                    sanPham.HINHANH = fileName;
                }
                else
                {
                    sanPham.HINHANH = "default.jpg";
                }
                db.Entry(sanPham).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.MANCC = new SelectList(db.NHACUNGCAPs, "MANCC", "TENNCC", sanPham.MANCC);
            ViewBag.MAKHO = new SelectList(db.QUANLYKHOes, "MAKHO", "DIADIEM", sanPham.MAKHO);
            return View("Sua", sanPham);
        }

        [PhanQuyen(QuyenChoPhep = "Quản lý")]
        public ActionResult Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            SANPHAM sanPham = db.SANPHAMs.Find(id);
            if (sanPham == null) return HttpNotFound();
            return View(sanPham);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [PhanQuyen(QuyenChoPhep = "Quản lý")]
        public ActionResult DeleteConfirmed(string id)
        {
            SANPHAM sanPham = db.SANPHAMs.Find(id);
            if (sanPham != null)
            {
                try
                {
                    db.SANPHAMs.Remove(sanPham);
                    db.SaveChanges();
                }
                catch
                {
                    ModelState.AddModelError("", "Không thể xóa vì sản phẩm này đã có hóa đơn!");
                    return View(sanPham);
                }
            }
            return RedirectToAction("Index");
        }

        // ================= 2. QUẢN LÝ ĐƠN HÀNG =================

        [PhanQuyen(QuyenChoPhep = "Quản lý,Nhân viên")]
        public ActionResult DanhSachDonHang()
        {
            var dsHoaDon = db.HOADONs.Include(h => h.KHACHHANG)
                                     .Include(h => h.NHANVIEN)
                                     .OrderByDescending(h => h.NGAYLAP).ToList();
            return View(dsHoaDon);
        }

        [PhanQuyen(QuyenChoPhep = "Quản lý,Nhân viên")]
        public ActionResult CapNhatDonHang(string maHD)
        {
            if (string.IsNullOrEmpty(maHD)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            HOADON hoaDon = db.HOADONs.Find(maHD);
            if (hoaDon == null) return HttpNotFound();

            ViewBag.ChiTiet = db.CHITIETHOADONs.Include(c => c.SANPHAM).Where(c => c.MAHD == maHD).ToList();
            return View(hoaDon);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatDonHang(string maHD, string TrangThai)
        {
            var hoaDon = db.HOADONs.Find(maHD);
            if (hoaDon != null)
            {
                hoaDon.TRANGTHAI = TrangThai;
                db.SaveChanges();
            }
            return RedirectToAction("DanhSachDonHang");
        }

        // ================= 3. CÁC ACTION GỌI HÀM SQL (BÁO CÁO) =================

        // Báo cáo doanh thu (Dùng Func SQL 2 & 3)
        [PhanQuyen(QuyenChoPhep = "Quản lý")]
        public ActionResult BaoCaoDoanhThu(string ngayChon, int? thangChon, int? namChon)
        {
            DateTime date = string.IsNullOrEmpty(ngayChon) ? DateTime.Now : DateTime.Parse(ngayChon);
            int thang = thangChon ?? DateTime.Now.Month;
            int nam = namChon ?? DateTime.Now.Year;

            ViewBag.KetQuaNgay = SqlFunc_DoanhThuNgay(date);
            ViewBag.KetQuaThang = SqlFunc_DoanhThuThang(thang, nam);

            ViewBag.NgayHienTai = date.ToString("yyyy-MM-dd");
            ViewBag.ThangHienTai = thang;
            ViewBag.NamHienTai = nam;

            return View();
        }

        [PhanQuyen(QuyenChoPhep = "Quản lý")]
        public ActionResult DanhSachNhanVien()
        {
            var listNV = db.NHANVIENs.Include(n => n.CHINHANH).ToList();
            Dictionary<string, int> dictTuoi = new Dictionary<string, int>();

            foreach (var nv in listNV)
            {
                dictTuoi.Add(nv.MANV, SqlFunc_TinhTuoi(nv.MANV));
            }
            ViewBag.ListTuoi = dictTuoi;
            return View(listNV);
        }

        [PhanQuyen(QuyenChoPhep = "Quản lý")]
        public ActionResult ThemNhanVien()
        {
            ViewBag.MACN = new SelectList(db.CHINHANHs, "MACN", "TENCN");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [PhanQuyen(QuyenChoPhep = "Quản lý")]
        public ActionResult ThemNhanVien(NHANVIEN nv)
        {
            if (ModelState.IsValid)
            {
                nv.MANV = GenerateId("NV");
                if (db.NHANVIENs.Any(x => x.SDT == nv.SDT || x.CCCD == nv.CCCD))
                {
                    ModelState.AddModelError("", "Số điện thoại hoặc CCCD đã tồn tại trong hệ thống!");
                    ViewBag.MACN = new SelectList(db.CHINHANHs, "MACN", "TENCN", nv.MACN);
                    return View(nv);
                }

                if (string.IsNullOrEmpty(nv.MATKHAU))
                {
                    nv.MATKHAU = "123";
                }
                db.NHANVIENs.Add(nv);
                db.SaveChanges();

                TempData["Success"] = "Thêm nhân viên thành công!";
                return RedirectToAction("DanhSachNhanVien");
            }

            ViewBag.MACN = new SelectList(db.CHINHANHs, "MACN", "TENCN", nv.MACN);
            return View(nv);
        }

        // Danh sách chi nhánh & Quản lý (Dùng Func SQL 4)
        public ActionResult DanhSachChiNhanh()
        {
            var listCN = db.CHINHANHs.ToList();
            Dictionary<string, string> dictQL = new Dictionary<string, string>();

            foreach (var cn in listCN)
            {
                dictQL.Add(cn.MACN, SqlFunc_LayTenQuanLy(cn.MACN));
            }
            ViewBag.ListQuanLy = dictQL;
            return View(listCN);
        }

        // Danh sách NCC & Số lượng (Dùng Func SQL 5)
        public ActionResult DanhSachNCC()
        {
            var listNCC = db.NHACUNGCAPs.ToList();
            Dictionary<string, int> dictDem = new Dictionary<string, int>();
            foreach (var ncc in listNCC)
            {
                dictDem.Add(ncc.MANCC, SqlFunc_DemSanPhamNCC(ncc.MANCC));
            }
            ViewBag.ListDemSP = dictDem;
            return View(listNCC);
        }

        public ActionResult ThemNCC() { return View(); }

        [HttpPost]
        public ActionResult ThemNCC(NHACUNGCAP ncc)
        {
            if (ModelState.IsValid)
            {
                ncc.MANCC = "NCC" + new Random().Next(1000, 9999);
                db.NHACUNGCAPs.Add(ncc);
                db.SaveChanges();
                return RedirectToAction("DanhSachNCC");
            }
            return View(ncc);
        }

        // ================= 4. KHUYẾN MÃI =================
        public ActionResult DanhSachKhuyenMai()
        {
            return View(db.KHUYENMAIs.Include(k => k.SANPHAM).ToList());
        }

        public ActionResult TaoKhuyenMai()
        {
            ViewBag.MASP = new SelectList(db.SANPHAMs, "MASP", "TENSP");
            return View();
        }

        [HttpPost]
        public ActionResult TaoKhuyenMai(KHUYENMAI km)
        {
            if (ModelState.IsValid)
            {
                km.MAKM = Guid.NewGuid().ToString().Substring(0, 7);
                db.KHUYENMAIs.Add(km);
                db.SaveChanges();
                return RedirectToAction("DanhSachKhuyenMai");
            }
            ViewBag.MASP = new SelectList(db.SANPHAMs, "MASP", "TENSP");
            return View(km);
        }

        [PhanQuyen(QuyenChoPhep = "Quản lý")]
        public ActionResult XoaKhuyenMai(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }

            KHUYENMAI km = db.KHUYENMAIs.Find(id);
            if (km == null)
            {
                return HttpNotFound();
            }
            return View(km);
        }

        [HttpPost, ActionName("XoaKhuyenMai")]
        [ValidateAntiForgeryToken]
        [PhanQuyen(QuyenChoPhep = "Quản lý")]
        public ActionResult XoaKhuyenMaiConfirmed(string id)
        {
            KHUYENMAI km = db.KHUYENMAIs.Find(id);
            if (km != null)
            {
                db.KHUYENMAIs.Remove(km);
                db.SaveChanges();
            }
            return RedirectToAction("DanhSachKhuyenMai");
        }
        // ================= 5. HỆ THỐNG ĐĂNG NHẬP ADMIN =================

        public ActionResult DangNhap() { return View(); }

        [HttpPost]
        public ActionResult DangNhap(string maNV, string matKhau)
        {
            var nv = db.NHANVIENs.FirstOrDefault(x => x.MANV == maNV);
            if (nv != null && matKhau == "123")
            {
                Session["AdminUser"] = nv;
                Session["ChucVu"] = nv.CHUCVU;
                return RedirectToAction("Index");
            }
            ViewBag.Error = "Sai mã hoặc mật khẩu!";
            return View();
        }

        public ActionResult DangXuat()
        {
            Session.Clear();
            return RedirectToAction("DangNhap");
        }

        // ================= 6. HÀM HỖ TRỢ (PRIVATE & SQL EXEC) =================

        private string GenerateId(string prefix)
        {
            string lastId = db.SANPHAMs.OrderByDescending(x => x.MASP).Select(x => x.MASP).FirstOrDefault();
            if (string.IsNullOrEmpty(lastId)) return prefix + "00001";
            string numPart = lastId.Substring(prefix.Length);
            if (int.TryParse(numPart, out int num)) return prefix + (num + 1).ToString("D5");
            return prefix + Guid.NewGuid().ToString().Substring(0, 5);
        }

        public int SqlFunc_TinhTuoi(string maNV)
        {
            return db.Database.SqlQuery<int?>("SELECT dbo.FUNC_TINHTUOI(@p0)", maNV).FirstOrDefault() ?? 0;
        }

        public decimal SqlFunc_DoanhThuNgay(DateTime ngay)
        {
            string ngayStr = ngay.ToString("yyyy-MM-dd");
            return db.Database.SqlQuery<decimal?>("SELECT dbo.fn_TongDoanhThuTheoNgay(@p0)", ngayStr).FirstOrDefault() ?? 0;
        }

        public decimal SqlFunc_DoanhThuThang(int thang, int nam)
        {
            return db.Database.SqlQuery<decimal?>("SELECT dbo.fn_TongDoanhThuTheoThang(@p0, @p1)", thang, nam).FirstOrDefault() ?? 0;
        }

        public string SqlFunc_LayTenQuanLy(string maCN)
        {
            return db.Database.SqlQuery<string>("SELECT dbo.FN_TENQL(@p0)", maCN).FirstOrDefault() ?? "N/A";
        }

        public int SqlFunc_DemSanPhamNCC(string maNCC)
        {
            return db.Database.SqlQuery<int?>("SELECT dbo.FN_DEMSP_NCC(@p0)", maNCC).FirstOrDefault() ?? 0;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}