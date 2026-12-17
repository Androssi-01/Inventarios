export const mensajeError = (err, porDefecto = 'No se pudo completar la operación.') => {
    if (err.response?.status === 403) return 'No tienes permisos para realizar esta acción.';
    if (err.response) return err.response.data?.detail ?? porDefecto;
    return 'No se pudo conectar con el servidor. Si la API estaba inactiva (nivel gratuito), espera unos segundos e intenta de nuevo.';
};