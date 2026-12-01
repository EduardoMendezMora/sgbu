using System.Data;
using Microsoft.Data.SqlClient;
using SGBU.Domain.Entidades;
using SGBU.Domain.Repositorios;

namespace SGBU.Data.Repositorios;

public class RepositorioParametros : IRepositorioParametros
{
    private readonly SqlConnection conexion;
    private readonly SqlTransaction transaccion;

    public RepositorioParametros(SqlConnection conexion, SqlTransaction transaccion)
    {
        this.conexion = conexion;
        this.transaccion = transaccion;
    }

    public async Task<ParametrosMulta> ObtenerMultaAsync()
    {
        // Si falta alguno, se usan los valores del enunciado.
        ParametrosMulta porDefecto = ParametrosMulta.PorDefecto();
        decimal porDia = await LeerAsync("MultaPorDia", porDefecto.MontoPorDia);
        decimal tope = await LeerAsync("TopeMulta", porDefecto.Tope);
        return new ParametrosMulta(porDia, tope);
    }

    public async Task GuardarMultaAsync(ParametrosMulta parametros)
    {
        await GuardarAsync("MultaPorDia", parametros.MontoPorDia);
        await GuardarAsync("TopeMulta", parametros.Tope);
    }

    private async Task<decimal> LeerAsync(string clave, decimal valorPorDefecto)
    {
        using SqlCommand cmd = new SqlCommand("SELECT Valor FROM Parametros WHERE Clave = @Clave", conexion, transaccion);
        cmd.Parameters.Add("@Clave", SqlDbType.NVarChar, 50).Value = clave;

        object? valor = await cmd.ExecuteScalarAsync();
        if (valor == null || valor == DBNull.Value)
        {
            return valorPorDefecto;
        }

        return (decimal)valor;
    }

    // Actualiza el valor; si la clave no existe, la inserta.
    private async Task GuardarAsync(string clave, decimal valor)
    {
        string sql = "UPDATE Parametros SET Valor = @Valor WHERE Clave = @Clave; " +
                     "IF @@ROWCOUNT = 0 INSERT INTO Parametros (Clave, Valor) VALUES (@Clave, @Valor);";
        using SqlCommand cmd = new SqlCommand(sql, conexion, transaccion);
        cmd.Parameters.Add("@Clave", SqlDbType.NVarChar, 50).Value = clave;
        SqlParameter parametroValor = cmd.Parameters.Add("@Valor", SqlDbType.Decimal);
        parametroValor.Precision = 10;
        parametroValor.Scale = 2;
        parametroValor.Value = valor;
        await cmd.ExecuteNonQueryAsync();
    }
}
