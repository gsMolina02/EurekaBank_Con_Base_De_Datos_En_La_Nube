package com.eurekabank.service;

import com.eurekabank.model.Cliente;
import com.eurekabank.model.Usuario;
import com.eurekabank.repository.ClienteRepository;
import com.eurekabank.repository.UsuarioRepository;
import org.mindrot.jbcrypt.BCrypt;

public class ClienteService {

    private final ClienteRepository clienteRepository = new ClienteRepository();
    private final UsuarioRepository usuarioRepository = new UsuarioRepository();

    public Usuario autenticar(String username, String password) {
        if (username == null || username.isBlank() || password == null || password.isBlank()) {
            return null;
        }
        Usuario usuario = usuarioRepository.buscarPorUsername(username.trim());
        boolean credencialesValidas = usuario != null
            && usuario.isActivo()
            && usuario.getPasswordHash() != null
            && BCrypt.checkpw(password, usuario.getPasswordHash());
        return credencialesValidas ? usuario : null;
    }

    public Cliente buscarPorId(Long idCliente) {
        return clienteRepository.buscarPorId(idCliente);
    }
}
