using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.CorrelativosVenta;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class CorrelativoVentaRepository : ICorrelativoVentaRepository
{
    private readonly AppDbContext _contexto;

    public CorrelativoVentaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<bool> ExistePorTiendaAsync(
        int tiendaId, CancellationToken ct = default)
    {
        return await _contexto.CorrelativosVenta.AnyAsync(
            c => c.TiendaId == tiendaId, ct);
    }

    public async Task<CorrelativoVenta?> ObtenerPorTiendaAsync(
        int organizacionId, int tiendaId, CancellationToken ct = default)
    {
        return await _contexto.CorrelativosVenta
            .FirstOrDefaultAsync(c =>
                c.TiendaId == tiendaId &&
                _contexto.Tiendas.Any(t =>
                    t.Id == c.TiendaId && t.OrganizacionId == organizacionId), ct);
    }

    public async Task<CorrelativoVenta?> ObtenerPorIdAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        return await _contexto.CorrelativosVenta
            .FirstOrDefaultAsync(c =>
                c.Id == id &&
                _contexto.Tiendas.Any(t =>
                    t.Id == c.TiendaId && t.OrganizacionId == organizacionId), ct);
    }

    public async Task AgregarAsync(
        CorrelativoVenta correlativo, CancellationToken ct = default)
    {
        await _contexto.CorrelativosVenta.AddAsync(correlativo, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException(
                "La tienda ya tiene una configuración de correlativo de venta.");
        }
        catch (DbUpdateException ex) when (EsViolacionDeClaveForanea(ex))
        {
            throw new ReglaDeDominioException(
                "La tienda del correlativo ya no es válida.");
        }
    }

    public async Task<CorrelativoAsignado> ObtenerSiguienteNumeroAsync(
        int tiendaId, CancellationToken ct = default)
    {
        var connection = _contexto.Database.GetDbConnection();
        var abrimosConexion = connection.State != ConnectionState.Open;

        if (abrimosConexion)
        {
            await connection.OpenAsync(ct);
        }

        try
        {
            await using var comando = connection.CreateCommand();
            comando.Transaction = _contexto.Database.CurrentTransaction?.GetDbTransaction();
            comando.CommandText = """
                UPDATE correlativo_venta
                SET ultimo_numero = ultimo_numero + 1
                WHERE tienda_id = @tienda_id AND activo = true
                RETURNING serie, ultimo_numero;
                """;
            comando.Parameters.Add(new NpgsqlParameter("tienda_id", tiendaId));

            await using (var reader = await comando.ExecuteReaderAsync(ct))
            {
                if (await reader.ReadAsync(ct))
                {
                    return new CorrelativoAsignado(
                        reader.GetString(0), reader.GetInt64(1));
                }
            }

            var existe = await _contexto.CorrelativosVenta.AnyAsync(
                c => c.TiendaId == tiendaId, ct);

            if (existe)
            {
                throw new ConflictoException(
                    "La configuración de correlativo de venta está inactiva.");
            }

            throw new NoEncontradoException(
                "La tienda no tiene una configuración de correlativo de venta.");
        }
        finally
        {
            if (abrimosConexion)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }

    private static bool EsViolacionDeClaveForanea(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23503" };
    }
}
