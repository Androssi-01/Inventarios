import { useEffect, useState } from 'react';
import axiosClient from '../api/axiosClient';
import { esAdmin } from '../utils/auth';
import { mensajeError } from '../utils/errores';

const FORM_VACIO = { productoId: '', proveedorId: '', precioCompra: '' };

export default function ProductosProveedores() {
    const [relaciones, setRelaciones] = useState(null);
    const [error, setError] = useState(null);
    const [errorAccion, setErrorAccion] = useState(null);
    const [pagina, setPagina] = useState(1);
    const [totalPaginas, setTotalPaginas] = useState(1);

    // Formulario (solo Admin)
    const [productos, setProductos] = useState([]);
    const [proveedores, setProveedores] = useState([]);
    const [form, setForm] = useState(FORM_VACIO);
    const [editando, setEditando] = useState(null);
    const [errorForm, setErrorForm] = useState(null);



    const cargar = () => {
        setError(null);
        axiosClient.get(`/productos-proveedores?Pagina=${pagina}&Tamano=5`)
            .then(response => {
                setRelaciones(response.data);
                setTotalPaginas(Math.max(response.data.totalPaginas, 1));
            })
            .catch(err => setError(mensajeError(err, 'Error al cargar las relaciones')));
    };

    useEffect(() => {
        cargar();
    }, [pagina]);

    // Catálogos para los selects (la API limita a 50 por página)
    useEffect(() => {
        if (!esAdmin()) return;
        Promise.all([
            axiosClient.get('/productos?Pagina=1&Tamano=50'),
            axiosClient.get('/proveedores?Pagina=1&Tamano=50'),
        ])
            .then(([p, v]) => {
                setProductos(p.data.items);
                setProveedores(v.data.items);
            })
            .catch(err => setErrorForm(mensajeError(err, 'No se pudieron cargar los catálogos.')));
    }, []);

    const cancelar = () => {
        setEditando(null);
        setForm(FORM_VACIO);
        setErrorForm(null);
    };

    const handleChange = (e) => {
        setErrorForm(null);
        setForm({ ...form, [e.target.name]: e.target.value });
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setErrorForm(null);
        try {
            if (editando) {
                await axiosClient.put(
                    `/productos-proveedores/${editando.productoId}/${editando.proveedorId}`,
                    { precioCompra: Number(form.precioCompra) });
            } else {
                await axiosClient.post('/productos-proveedores', {
                    productoId: Number(form.productoId),
                    proveedorId: Number(form.proveedorId),
                    precioCompra: Number(form.precioCompra),
                });
            }
            cancelar();
            cargar();
        } catch (err) {
            setErrorForm(mensajeError(err));
        }
    };

    const handleEditar = (rel) => {
        setEditando(rel);
        setErrorForm(null);
        setForm({
            productoId: rel.productoId,
            proveedorId: rel.proveedorId,
            precioCompra: rel.precioCompra,
        });
    };

    const handleEliminar = async (rel) => {
        if (!window.confirm(`¿Quitar a ${rel.nombreProveedor} como proveedor de ${rel.nombreProducto}?`)) return;
        setErrorAccion(null);
        setErrorForm(null);
        try {
            await axiosClient.delete(`/productos-proveedores/${rel.productoId}/${rel.proveedorId}`);
            if (relaciones.items.length === 1 && pagina > 1) setPagina(pagina - 1);
            else cargar();
        } catch (err) {
            setErrorAccion(mensajeError(err, 'No se pudo eliminar la relación.'));
        }
    };

    if (error) return (
        <div className="container mt-5">
            <div className="alert alert-danger d-flex align-items-center">
                <span>{error}</span>
                <button className="btn btn-sm btn-outline-danger ms-auto" onClick={cargar}>
                    Reintentar
                </button>
            </div>
        </div>
    );

    return (
        <div className="container mt-5">
            <h2 className="mb-2 text-dark fw-bold">Relaciones Producto–Proveedor</h2>
            <p className="text-muted mb-4">
                Tabla intermedia de una relación muchos a muchos: un producto puede tener varios
                proveedores y un proveedor varios productos, con un precio de compra por cada par.
            </p>

            {errorAccion && (
                <div className="alert alert-danger alert-dismissible py-2">
                    {errorAccion}
                    <button type="button" className="btn-close" onClick={() => setErrorAccion(null)} />
                </div>
            )}

            {esAdmin() ? (
                <div className="card shadow-sm mb-5 border-0">
                    <div className="card-body p-4 bg-light rounded">
                        <h4 className="card-title mb-4 text-success fw-bold">
                            {editando ? '✏️ Editar precio de compra' : '🔗 Asociar producto y proveedor'}
                        </h4>

                        {errorForm && <div className="alert alert-danger py-2">{errorForm}</div>}

                        <form onSubmit={handleSubmit}>
                            <div className="row">
                                <div className="col-md-4 mb-3">
                                    <label className="form-label fw-semibold">Producto</label>
                                    <select name="productoId" className="form-select shadow-sm"
                                        value={form.productoId} onChange={handleChange}
                                        required disabled={editando !== null}>
                                        <option value="">Selecciona…</option>
                                        {productos.map(p => (
                                            <option key={p.id} value={p.id}>{p.sku} — {p.nombre}</option>
                                        ))}
                                    </select>
                                </div>
                                <div className="col-md-4 mb-3">
                                    <label className="form-label fw-semibold">Proveedor</label>
                                    <select name="proveedorId" className="form-select shadow-sm"
                                        value={form.proveedorId} onChange={handleChange}
                                        required disabled={editando !== null}>
                                        <option value="">Selecciona…</option>
                                        {proveedores.map(v => (
                                            <option key={v.id} value={v.id}>{v.nombreEmpresa}</option>
                                        ))}
                                    </select>
                                </div>
                                <div className="col-md-4 mb-3">
                                    <label className="form-label fw-semibold">Precio de compra</label>
                                    <input type="number" step="0.01" min="0" name="precioCompra"
                                        className="form-control shadow-sm"
                                        value={form.precioCompra} onChange={handleChange} required />
                                </div>
                            </div>
                            <button type="submit" className="btn btn-success px-4 me-2">
                                {editando ? 'Actualizar' : 'Guardar'}
                            </button>
                            {editando && (
                                <button type="button" className="btn btn-secondary" onClick={cancelar}>
                                    Cancelar
                                </button>
                            )}
                        </form>
                    </div>
                </div>
            ) : (
                <div className="alert alert-info py-2">
                    Cuenta de demostración: solo lectura.
                </div>
            )}

            {!relaciones ? (
                <div className="alert alert-info">Cargando relaciones...</div>
            ) : (
                <>
                    <div className="card shadow-sm mb-3">
                        <div className="card-body p-0">
                            <table className="table table-hover table-striped mb-0 text-start">
                                <thead className="table-dark">
                                    <tr>
                                        <th>Producto</th>
                                        <th>Proveedor</th>
                                        <th>Precio de compra</th>
                                        <th>Fecha de asociación</th>
                                        {esAdmin() && <th className="text-center">Acciones</th>}
                                    </tr>
                                </thead>
                                <tbody className="align-middle">
                                    {relaciones.items.length === 0 && (
                                        <tr>
                                            <td colSpan={esAdmin() ? 5 : 4} className="text-center text-muted py-4">
                                                No hay relaciones registradas.
                                            </td>
                                        </tr>
                                    )}
                                    {relaciones.items.map(rel => (
                                        <tr key={`${rel.productoId}-${rel.proveedorId}`}>
                                            <td className="fw-semibold">{rel.nombreProducto}</td>
                                            <td>{rel.nombreProveedor}</td>
                                            <td>${Number(rel.precioCompra).toFixed(2)}</td>
                                            <td>{new Date(rel.fechaAsociacion).toLocaleDateString('es-MX')}</td>
                                            {esAdmin() && (
                                                <td className="text-center">
                                                    <button className="btn btn-sm btn-outline-primary me-2"
                                                        onClick={() => handleEditar(rel)}>
                                                        ✏️ Editar
                                                    </button>
                                                    <button className="btn btn-sm btn-outline-danger"
                                                        onClick={() => handleEliminar(rel)}>
                                                        🗑️ Quitar
                                                    </button>
                                                </td>
                                            )}
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                    </div>

                    <div className="d-flex justify-content-between align-items-center">
                        <span className="text-muted">
                            Página <strong>{relaciones.paginaActual}</strong> de <strong>{totalPaginas}</strong>
                        </span>
                        <div>
                            <button className="btn btn-outline-secondary me-2"
                                disabled={pagina <= 1} onClick={() => setPagina(pagina - 1)}>
                                ⬅️ Anterior
                            </button>
                            <button className="btn btn-outline-secondary"
                                disabled={pagina >= totalPaginas} onClick={() => setPagina(pagina + 1)}>
                                Siguiente ➡️
                            </button>
                        </div>
                    </div>
                </>
            )}
        </div>
    );
}