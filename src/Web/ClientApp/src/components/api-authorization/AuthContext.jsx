import { createContext, useContext, useState, useEffect } from 'react';
import { LoginRequest, RegisterRequest } from '../../web-api-client';
import { api, getCsrfToken } from '../../api/api-client';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
    const [isAuthenticated, setIsAuthenticated] = useState(false);
    const [isLoading, setIsLoading] = useState(true);

    useEffect(() => {
        const initialize = async () => {
            try {
                await api.refreshCsrfToken();
            } catch (error) {
                console.error('CSRF initialization failed:', error);
            }

            try {
                await api.users.infoGET();
                setIsAuthenticated(true);
            } catch {
                setIsAuthenticated(false);
            } finally {
                setIsLoading(false);
            }
        };

        initialize();
    }, []);

    const login = async (email, password) => {
        await api.users.login(
            true,
            undefined,
            getCsrfToken(),
            new LoginRequest({ email, password })
        );

        await api.refreshCsrfToken();
        setIsAuthenticated(true);
    };

    const register = async (email, password) => {
        await api.users.register(
            getCsrfToken(),
            new RegisterRequest({ email, password })
        );
    };

    const logout = async () => {
        await api.users.logout();
        setIsAuthenticated(false);
        await api.refreshCsrfToken();
    };

    return (
        <AuthContext.Provider
            value={{ isAuthenticated, isLoading, login, register, logout }}
        >
            {children}
        </AuthContext.Provider>
    );
}

export const useAuth = () => useContext(AuthContext);