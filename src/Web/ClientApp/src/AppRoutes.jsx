import { NotesWorkspace } from './features/notes/NotesWorkspace';
import { LoginPage } from './components/api-authorization/LoginPage';
import { RegisterPage } from './components/api-authorization/RegisterPage';
import { ProtectedRoute } from './components/api-authorization/ProtectedRoute';

const AppRoutes = [
    {
        index: true,
        element: (
            <ProtectedRoute>
                <NotesWorkspace />
            </ProtectedRoute>
        ),
    },
    {
        path: '/login',
        element: <LoginPage />,
    },
    {
        path: '/register',
        element: <RegisterPage />,
    },
];

export default AppRoutes;