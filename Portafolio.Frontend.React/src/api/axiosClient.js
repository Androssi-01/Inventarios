import axios from 'axios';

const axiosClient = axios.create({
    baseURL: import.meta.env.VITE_API_URL || '/api',
    headers: { 'Content-Type': 'application/json' }
});

// 1. INTERCEPTOR DE PETICIÓN 
// Esto atrapa cada petición antes de que salga y le inyecta el token
axiosClient.interceptors.request.use(
    (config) => {
        const token = localStorage.getItem('accessToken');

        if (token) {
            config.headers.Authorization = `Bearer ${token}`;
        }
        return config;
    },
    (error) => {
        return Promise.reject(error);
    }
);

// 2. INTERCEPTOR DE RESPUESTA.
axiosClient.interceptors.response.use(
    (response) => response,
    (error) => {
        const esLogin = error.config?.url?.includes('/auth/login');
        if (error.response?.status === 401 && !esLogin) {
            localStorage.removeItem('accessToken');
            localStorage.removeItem('rol');
            window.location.href = '/';

        }
        return Promise.reject(error);
    }
);

export default axiosClient;