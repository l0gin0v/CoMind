import { createContext, useContext, useState, useEffect } from 'react';
import { LoginRequest, RegisterRequest } from '../../web-api-client';
import { api, getCsrfToken } from '../../api/api-client';

const AuthContext = createContext(null);
const OFFLINE_AUTH_KEY = 'comind-offline-auth';

export function AuthProvider({ children }) {
    const [isAuthenticated, setIsAuthenticated] = useState(false);
    const [isLoading, setIsLoading] = useState(true);

    useEffect(() => {
        const initialize = async () => {
            try {
                await api.refreshCsrfToken();
            } catch { }

            try {
                await api.users.infoGET();
                localStorage.setItem(OFFLINE_AUTH_KEY, 'true');
                setIsAuthenticated(true);
            } catch {
                const canUseOffline =
                    !navigator.onLine &&
                    localStorage.getItem(OFFLINE_AUTH_KEY) === 'true';

                setIsAuthenticated(canUseOffline);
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
        localStorage.setItem(OFFLINE_AUTH_KEY, 'true');
        setIsAuthenticated(true);
    };

    const register = async (email, password) => {
        await api.users.register(
            getCsrfToken(),
            new RegisterRequest({ email, password })
        );
    };

    const logout = async () => {
        try {
            if (navigator.onLine) {
                await api.users.logout();
            }
        } finally {
            localStorage.removeItem(OFFLINE_AUTH_KEY);
            setIsAuthenticated(false);
        }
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