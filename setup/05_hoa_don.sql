/* Bảng HoaDon: thông tin yêu cầu xuất hóa đơn của đơn hàng và kết quả xuất hóa đơn.
   Mỗi đơn có tối đa một dòng. SoHoaDon = NULL nghĩa là mới ghi nhận yêu cầu, chưa xuất.
   Hóa đơn đã xuất (SoHoaDon có giá trị) không được sửa. */
IF OBJECT_ID(N'dbo.HoaDon', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HoaDon
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HoaDon PRIMARY KEY,
        DonHangId   INT           NOT NULL,
        TenDonVi    NVARCHAR(200) NOT NULL,
        MaSoThue    NVARCHAR(14)  NOT NULL,
        DiaChiDonVi NVARCHAR(300) NOT NULL,
        EmailNhan   NVARCHAR(150) NOT NULL,
        NgayYeuCau  DATETIME2     NOT NULL CONSTRAINT DF_HoaDon_NgayYeuCau DEFAULT (GETDATE()),
        SoHoaDon    NVARCHAR(20)  NULL,
        NgayXuat    DATETIME2     NULL,
        NguoiXuatId NVARCHAR(450) NULL,
        CONSTRAINT FK_HoaDon_DonHang FOREIGN KEY (DonHangId) REFERENCES dbo.DonHang (Id),
        CONSTRAINT UQ_HoaDon_DonHang UNIQUE (DonHangId)
    );

    -- Số hóa đơn không được trùng (bỏ qua các dòng chưa xuất)
    CREATE UNIQUE INDEX UX_HoaDon_SoHoaDon ON dbo.HoaDon (SoHoaDon) WHERE SoHoaDon IS NOT NULL;
END
GO
