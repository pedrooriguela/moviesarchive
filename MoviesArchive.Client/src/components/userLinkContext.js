import { createContext } from 'react'

// Função que abre o perfil de alguém: (userId) => void. Fornecida pelo App, para qualquer
// componente (avaliação, resposta, aviso) poder linkar o autor sem repassar a função tela a tela.
export const OpenUserContext = createContext(null)
