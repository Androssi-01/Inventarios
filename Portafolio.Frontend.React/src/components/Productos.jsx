import { useEffect, useState } from 'react';
import axiosClient from '../api/axiosClient';
import ProductoForm from './ProductoForm';
import { esAdmin } from '../utils/auth';
import { mensajeError } from '../utils/errores';

export default function Productos() {
    const [productos, setProductos] = useState(null);
    const [error, setError] = useState(null);
    const [productoEditando, setProductoEditando] = useState(null);
    const [pagina, setPagina] = useState(1);
    const [totalPaginas, setTotalPaginas] = useState(1);
    const [errorAccion, setErrorAccion] = useState(null);

    const cargarProductos = () => {
        setError(null);
        axiosClient.get(`/productos?Pagina=${pagina}&Tamano=5`)
            .then(response => {
                setProductos(response.data);
                setTotalPaginas(response.data.totalPaginas);
            })
            .catch(err => setError(mensajeError(err, 'Error al cargar los productos')));
    };

    useEffect(() => {
        cargarProductos();
    }, [pagina]);


    const handleEliminar = async (id) => {
        if (!window.confirm("¿Estás seguro de eliminar este producto?")) return;
        setErrorAccion(null);
        try {
            await axiosClient.delete(`/productos/${id}`);
            if (productoEditando?.id === id) setProductoEditando(null);
            if (productos.items.length === 1 && pagina > 1) setPagina(pagina - 1);
            else cargarProductos();
        } catch (err) {
            setErrorAccion(mensajeError(err, 'No se pudo eliminar el registro.'));
        }
    };

    if (error) return (
        <div className="container mt-5">
            <div className="alert alert-danger d-flex align-items-center">
                <span>{error}</span>
                <button className="btn btn-sm btn-outline-danger ms-auto" onClick={cargarProductos}>
                    Reintentar
                </button>
            </div>
        </div>
    );

    return (
        <div className="container mt-5">
            <h2 className="mb-4 text-dark fw-bold">Gestión de Productos</h2>

            {errorAccion && (
                <div className="alert alert-danger alert-dismissible py-2">
                    {errorAccion}
                    <button type="button" className="btn-close" onClick={() => setErrorAccion(null)} />
                </div>
            )}

            {esAdmin() && <ProductoForm
                key={productoEditando ? productoEditando.id : 'nuevo'}
                onProductoCreado={cargarProductos}
                productoEditando={productoEditando}
                onCancelarEdicion={() => setProductoEditando(null)}
            />}
            {!esAdmin() && (
                <div className="alert alert-info py-2">
                    Cuenta de demostración: solo lectura.
                </div>
            )}

            {!productos ? (
                <div className="alert alert-info">Cargando productos...</div>
            ) : (
                <>
                    <div className="card shadow-sm">
                        <div className="card-body p-0">
                            <table className="table table-hover table-striped mb-0 text-start">
                                <thead className="table-dark">
                                    <tr>
                                        <th>Sku</th>
                                        <th>Nombre</th>
                                        <th>Precio</th>
                                        <th>Stock</th>
                                        <th>Descripcion</th>
                                        <th>Estado</th>
                                        <th>Fecha de Creación</th>
                                        {esAdmin() && (
                                            <>
                                                <th className="text-center">Acciones</th>
                                            </>)}
                                    </tr>
                                </thead>
                                <tbody className="align-middle">
                                    {productos.items.map(prod => (
                                        <tr key={prod.id}>
                                            <td className="fw-bold">{prod.sku}</td>
                                            <td>{prod.nombre}</td>
                                            <td>${parseFloat(prod.precio).toFixed(2)}</td>
                                            <td className={prod.stock < 5 ? 'text-danger fw-bold' : ''}>{prod.stock}</td>
                                            <td>{prod.descripcion}</td>
                                            <td>
                                                <span className={`badge ${prod.activo ? 'bg-success' : 'bg-danger'}`}>
                                                    {prod.activo ? 'Activo' : 'Inactivo'}
                                                </span>
                                            </td>
                                            <td>
                                                {new Date(prod.fechaCreacion).toLocaleDateString('es-MX')}
                                            </td>
                                            {esAdmin() && (
                                                <>
                                                    <td className="text-center">
                                                        <button className="btn btn-sm btn-outline-primary me-2" onClick={() => setProductoEditando(prod)}>
                                                            ✏️ Editar
                                                        </button>
                                                        <button className="btn btn-sm btn-outline-danger" onClick={() => handleEliminar(prod.id)}>
                                                            🗑️ Eliminar
                                                        </button>
                                                    </td>
                                                </>)
                                            }
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                    </div>

                    <div className="d-flex justify-content-between align-items-center">
                        <span className="text-muted">
                            Página <strong>{productos.paginaActual}</strong> de <strong>{totalPaginas}</strong>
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
            )}
        </div>
    );
}
