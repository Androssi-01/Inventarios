import { lazy, Suspense } from 'react';
import { BrowserRouter, Routes, Route, Link } from 'react-router-dom';
import Clientes from './components/Clientes';
import Productos from './components/Productos';
import Proveedores from './components/Proveedores';
import Login from './components/Login';
import { haySesionValida } from './utils/auth';
import './App.css';
import ProductosProveedores from './components/ProductosProveedores';

const ApiDocs = lazy(() => import('./components/ApiDocs'));

function App() {
  const handleLogout = () => {
    localStorage.removeItem('accessToken');
    localStorage.removeItem('rol');
    window.location.href = '/';
  };

  if (!haySesionValida()) {
    // Limpia restos de una sesión vencida o corrupta
    localStorage.removeItem('accessToken');
    localStorage.removeItem('rol');
    return <Login />;
  }
  return (
    <BrowserRouter>
      <nav className="navbar navbar-expand-lg navbar-dark bg-dark mb-4">
        <div className="container">
          <span className="navbar-brand">Portafolio FullStack</span>
          <div className="navbar-nav w-100 d-flex align-items-center">
            <Link className="nav-link" to="/">Clientes</Link>
            <Link className="nav-link" to="/productos">Productos</Link>
            <Link className="nav-link" to="/proveedores">Proveedores</Link>
            <Link className="nav-link" to="/relaciones">Relaciones</Link>   {/* junto a los otros Link */}
            <Link className="nav-link" to="/api-docs">API Docs</Link>
            <button onClick={handleLogout} className="btn btn-sm btn-outline-danger ms-auto">
              Cerrar Sesión
            </button>
          </div>
        </div>
      </nav>

      <Routes>
        <Route path="/" element={<Clientes />} />
        <Route path="/productos" element={<Productos />} />
        <Route path="/proveedores" element={<Proveedores />} />
        <Route path="/relaciones" element={<ProductosProveedores />} />  {/* junto a las otras Route */}
        <Route path="/api-docs" element={<Suspense fallback={<p>Cargando…</p>}><ApiDocs /></Suspense>} />
        <Route path="*" element={<Clientes />} />
      </Routes>
    </BrowserRouter>
  );
}

export default App;