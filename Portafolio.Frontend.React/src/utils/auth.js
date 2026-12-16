export const esAdmin = () => localStorage.getItem('rol') === 'Admin';

export const haySesionValida = () => {
    const token = localStorage.getItem('accessToken');
    if (!token) return false;
    try {
        const base64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
        const payload = JSON.parse(atob(base64));
        return payload.exp * 1000 > Date.now();
    } catch {
        return false;
    }
};