import { useEffect, useState } from "react";
import axiosClient from '../api/axiosClient';
import ClienteForm from "./ClienteForm";
import { esAdmin } from '../utils/auth';
import { mensajeError } from '../utils/errores';

export default function Clientes() {
    const [clientes, setClientes] = useState(null);
    const [error, setError] = useState(null);
    const [clienteEditando, setClienteEditando] = useState(null);
    const [pagina, setPagina] = useState(1);
    const [totalPaginas, setTotalPaginas] = useState(1);
    const [errorAccion, setErrorAccion] = useState(null);


    const cargarClientes = () => {
        setError(null);
        axiosClient.get(`/clientes?Pagina=${pagina}&Tamano=5`)
            .then(response => {
                setClientes(response.data);
                setTotalPaginas(response.data.totalPaginas);
            })
            .catch(err => setError(mensajeError(err, 'Error al cargar los clientes')));
    };

    useEffect(() => {
        cargarClientes();
    }, [pagina]);


    const handleEliminar = async (id) => {
        if (!window.confirm("¿Estás seguro de eliminar este cliente?")) return;
        setErrorAccion(null);
        try {
            await axiosClient.delete(`/clientes/${id}`);
            if (clienteEditando?.id === id) setClienteEditando(null);
            if (clientes.items.length === 1 && pagina > 1) setPagina(pagina - 1);
            else cargarClientes();
        } catch (err) {
            setErrorAccion(mensajeError(err, 'No se pudo eliminar el registro.'));
        }
    };

    if (error) return (
        <div className="container mt-5">
            <div className="alert alert-danger d-flex align-items-center">
                <span>{error}</span>
                <button className="btn btn-sm btn-outline-danger ms-auto" onClick={cargarClientes}>
                    Reintentar
                </button>
            </div>
        </div>
    );

    return (
        <div className="container mt-5">
            <h2 className="mb-4 text-dark fw-bold">Gestión de Clientes</h2>

            {errorAccion && (
                <div className="alert alert-danger alert-dismissible py-2">
                    {errorAccion}
                    <button type="button" className="btn-close" onClick={() => setErrorAccion(null)} />
                </div>
            )}

            {esAdmin() && <ClienteForm
                key={clienteEditando ? clienteEditando.id : 'nuevo'}
                onClienteCreado={cargarClientes}
                clienteEditando={clienteEditando}
                onCancelarEdicion={() => setClienteEditando(null)}
            />}

            {!esAdmin() && (
                <div className="alert alert-info py-2">
                    Cuenta de demostración: solo lectura.
                </div>
            )}

            {!clientes ? (
                <div className="alert alert-info">Cargando clientes...</div>
            ) : (
                <>
                    <div className="card shadow-sm mb-3">
                        <div className="card-body p-0">
                            <table className="table table-hover table-striped mb-0 text-start">
                                <thead className="table-dark">
                                    <tr>
                                        <th>ID</th>
                                        <th>Nombre</th>
                                        <th>Email</th>
                                        <th>Teléfono</th>
                                        <th>Estado</th>
                                        {esAdmin() && (
                                            <>
                                                <th className="text-center">Acciones</th>
                                            </>)}
                                    </tr>
                                </thead>
                                <tbody className="align-middle">
                                    {clientes.items.map(cliente => (
                                        <tr key={cliente.id}>
                                            <td className="fw-bold">{cliente.id}</td>
                                            <td className="fw-semibold">{cliente.nombre}</td>
                                            <td>{cliente.email}</td>
                                            <td>{cliente.telefono || 'N/A'}</td>
                                            <td>
                                                <span className={`badge ${cliente.activo ? 'bg-success' : 'bg-danger'}`}>
                                                    {cliente.activo ? 'Activo' : 'Inactivo'}
                                                </span>
                                            </td>
                                            {esAdmin() && (
                                                <>
                                                    <td className="text-center">

                                                        <button className="btn btn-sm btn-outline-primary me-2" onClick={() => setClienteEditando(cliente)}>
                                                            ✏️ Editar
                                                        </button>
                                                        <button className="btn btn-sm btn-outline-danger" onClick={() => handleEliminar(cliente.id)}>
                                                            🗑️ Eliminar
                                                        </button>

                                                    </td>
                                                </>)}
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                    </div>

                    <div className="d-flex justify-content-between align-items-center">
                        <span className="text-muted">
                            Página <strong>{clientes.paginaActual}</strong> de <strong>{totalPaginas}</strong>
                        </span>
                        <div>
                            <button
                                className="btn btn-outline-secondary me-2"
                                disabled={pagina === 1}
                                onClick={() => setPagina(pagina - 1)}
                            >
                                ⬅️ Anterior
                            </button>
                            <button
                                className="btn btn-outline-secondary"
                                disabled={pagina === totalPaginas}
                                onClick={() => setPagina(pagina + 1)}
                            >
                                Siguiente ➡️
                            </button>
                        </div>
                    </div>
                </>
            )
            }
        </div >
    );
}