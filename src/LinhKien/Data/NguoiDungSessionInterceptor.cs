using System.Data.Common;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace LinhKien.Data;

/// <summary>
/// Mỗi khi mở kết nối SQL Server, gán mã người dùng đang đăng nhập vào SESSION_CONTEXT('NguoiDungId').
/// Trigger trg_NhatKy_SanPham đọc giá trị này để biết AI là người đổi giá hoặc tồn kho.
/// </summary>
public class NguoiDungSessionInterceptor : DbConnectionInterceptor
{
    private readonly IHttpContextAccessor _http;

    public NguoiDungSessionInterceptor(IHttpContextAccessor http) => _http = http;

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var cmd = TaoLenh(connection);
        cmd.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData,
                                                     CancellationToken cancellationToken = default)
    {
        await using var cmd = TaoLenh(connection);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private DbCommand TaoLenh(DbConnection connection)
    {
        var id = _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);   // không có yêu cầu web (seed) thì NULL

        var cmd = connection.CreateCommand();
        cmd.CommandText = "EXEC sys.sp_set_session_context @key = N'NguoiDungId', @value = @v;";
        var p = cmd.CreateParameter();
        p.ParameterName = "@v";
        p.Value = (object?)id ?? DBNull.Value;
        cmd.Parameters.Add(p);
        return cmd;
    }
}
